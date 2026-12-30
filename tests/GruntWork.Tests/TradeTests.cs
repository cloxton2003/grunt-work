using System.Numerics;
using GruntWork.Core;

namespace GruntWork.Tests;

public sealed class TradeTests
{
    private static Siege Yard(int count = 1)
    {
        var party = new Party();
        for (int i = 0; i < count; i++) party.Join($"Pad{i}");
        return new Siege(party, Mode.Endless, false, 19);
    }

    private static void Learn(Worker worker, params Perk[] skills)
    {
        foreach (var id in skills) worker.Skills[(int)id]++;
    }

    private static void Wait(Siege world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Tick(_ => default);
    }

    [Fact]
    public void EachTradeHasFourUniqueSkillsOneMasteryAndOneEvolution()
    {
        Assert.Equal(Enum.GetValues<Perk>(), Catalog.Perks.Select(p => p.Id));
        foreach (var path in Catalog.Trades)
        {
            var cards = Catalog.Perks.Where(p => p.Trade == path).ToArray();
            Assert.Equal(4, cards.Count(p => p.Tier == Tier.Trade));
            Assert.Single(cards, p => p.Tier == Tier.Mastery);
            Assert.Single(cards, p => p.Tier == Tier.Evolution);
            Assert.All(cards, card => Assert.Equal(1, card.Cap));
        }
        foreach (var recruit in Roster.All)
        {
            if (recruit.Specialty is Perk id) Assert.Equal(Tier.Trade, Catalog.Get(id).Tier);
            Assert.NotEmpty(recruit.Detail);
        }
    }

    [Fact]
    public void SpecializedSlotsApplyToIncomingItemsAndPassesWithoutBoostingOtherLoads()
    {
        var world = Yard(2);
        var sender = world.Crew[0];
        var receiver = world.Crew[1];
        Learn(receiver, Perk.Grip);
        Learn(sender, Perk.Relay, Perk.Timber);
        Assert.Equal(4, sender.CapacityFor(Item.Log));
        Assert.Equal(2, sender.CapacityFor(Item.Arrows));
        sender.Position = new(430, 424);
        receiver.Position = new(330, 424);
        sender.Cargo = Item.Ore;
        sender.Count = 2;
        receiver.Cargo = Item.Ore;
        receiver.Count = 2;
        world.Tick(s => new(default, 0, 0, s.Number == 0, false, false));
        Assert.Equal(4, receiver.Count);
        Assert.Equal(0, sender.Count);
        Assert.All(world.Crew, w => Assert.True(w.Sprint > 0));
    }

    [Fact]
    public void CharacterInfoIsLocalAndDoesNotReplaceCustomize()
    {
        var game = new Session(new());
        var captain = new Reading("A", "A", default);
        var second = new Reading("B", "B", default);
        for (int i = 0; i < 3; i++)
        {
            game.Tick([captain with { A = true }, second with { A = true }]);
            game.Tick([captain, second]);
        }
        game.Tick([captain with { Info = true }, second with { Customize = true }]);
        Assert.True(game.Team.Members[0].Inspecting);
        Assert.False(game.Team.Members[1].Inspecting);
        Assert.Equal(LobbyPanel.Colours, game.Team.Members[1].Panel);
        game.Tick([captain, second]);
        game.Tick([captain with { B = true }, second]);
        Assert.Equal(Page.Lobby, game.Page);
        Assert.False(game.Team.Members[0].Inspecting);
    }

    [Fact]
    public void ChainFireAndDefenderProgressApplyToTheDeliveredBundle()
    {
        var world = Yard();
        var worker = world.Crew[0];
        Learn(worker, Perk.Heads, Perk.Chain);
        Assert.Equal(1, worker.PiercingShots);
        Learn(worker, Perk.Patch);
        Assert.Equal(2, worker.PiercingShots);
        Learn(worker, Perk.Fire, Perk.Reinforced);
        worker.Position = Archer.Dock(-1);
        worker.Cargo = Item.Arrows;
        worker.Count = 1;
        Wait(world, 1);
        Assert.Equal(3, world.Tower(-1).Pierce);
        Assert.All(world.Towers, tower => Assert.Equal(1, tower.Charge));
        Assert.Equal(1, worker.Volleys);
    }

    [Fact]
    public void FullSiegeStillCapsWhileEndlessCanSettleManyPriceSteps()
    {
        var party = new Party();
        party.Join("A");
        var full = new Siege(party, Mode.Full, false, 1);
        Assert.Equal((19, 0), full.Settle(0, 5000));
        var endless = Yard(2);
        int xp = Enumerable.Range(0, 110).Sum(endless.CostAt);
        Assert.Equal((110, 2), endless.Settle(0, xp + 2));
    }

    [Fact]
    public void HotPocketEvolvesToInstantIronWithoutRepeatedSwapsAtTheMine()
    {
        var world = Yard();
        var worker = world.Crew[0];
        Learn(worker, Perk.Smelt);
        worker.Cargo = Item.Ore;
        worker.Count = 1;
        Wait(world, 3 * Siege.TickRate - 1);
        Assert.Equal(Item.Ore, worker.Cargo);
        Wait(world, 1);
        Assert.Equal(Item.Iron, worker.Cargo);
        Learn(worker, Perk.Furnace, Perk.Echo);
        worker.Position = world.Pads.Single(p => p.Item == Item.Ore && p.Job == Job.Gather).At;
        Wait(world, 170);
        Assert.Equal(Item.Iron, worker.Cargo);
        Assert.Equal(2, worker.Count);
        Assert.Equal(1, world.Reserve[(int)Item.Iron]);
    }

    [Fact]
    public void ForgeBonusesFollowTheSupplierAndDoNotSpeedUpEarlierStock()
    {
        var world = Yard();
        var worker = world.Crew[0];
        Learn(worker, Perk.Bellows, Perk.Echo);
        var forge = world.Machines[0];
        forge.Stock[(int)Item.Ore] = 1;
        worker.Position = world.Pads.Single(p => p.Job == Job.Input && p.Machine == forge).At;
        worker.Cargo = Item.Ore;
        worker.Count = 1;
        Wait(world, 110);
        Assert.Equal(0, forge.Stock[(int)Item.Iron]);
        Wait(world, 40);
        Assert.Equal(1, forge.Stock[(int)Item.Iron]);
        Wait(world, 100);
        Assert.Equal(3, forge.Stock[(int)Item.Iron]);
        Assert.Equal(0, forge.Stock[(int)Item.Ore]);
    }

    [Fact]
    public void LuckyOverflowWaitsAtTheSourceAndDoesNotRerollOnPickup()
    {
        var world = Yard();
        var worker = world.Crew[0];
        Learn(worker, Perk.Luck, Perk.Mother, Perk.Lumber);
        worker.Position = world.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Log).At;
        for (int i = 0; i < 3; i++)
        {
            worker.Count = 0;
            Array.Clear(world.Reserve);
            Wait(world, 38);
        }
        Assert.Equal(2, worker.Count);
        Assert.Equal(2, world.Reserve[(int)Item.Log]);
        worker.Count = 0;
        Wait(world, 13);
        Assert.Equal(2, worker.Count);
        Assert.Equal(0, world.Reserve[(int)Item.Log]);
    }

    [Fact]
    public void EachTowerExtendsTheWholeCrewsRallyOnceButChainFireDoesNot()
    {
        var world = Yard(2);
        Wait(world, -world.Clock);
        var leader = world.Crew[0];
        var courier = world.Crew[1];
        Learn(leader, Perk.Motivator, Perk.Chief, Perk.Warlord);
        Learn(courier, Perk.Chain);
        leader.Position = world.Band;
        Wait(world, Siege.TickRate);

        void Supply(int side, int bundles)
        {
            courier.Position = Archer.Dock(side);
            courier.Cargo = Item.Arrows;
            courier.Count = bundles;
            Wait(world, 1);
            Assert.Equal(0, courier.Count);
        }

        Supply(-1, 2);
        Assert.True(world.Tower(-1).ExtendedRally);
        Assert.False(world.Tower(1).ExtendedRally);
        Assert.Equal(13 * Siege.TickRate - 1, world.RallyTicks);
        Supply(-1, 1);
        Assert.Equal(13 * Siege.TickRate - 2, world.RallyTicks);
        Supply(1, 1);
        Assert.Equal(16 * Siege.TickRate - 3, world.RallyTicks);
        Wait(world, 10 * Siege.TickRate);
        Assert.Equal(4, courier.CapacityFor(Item.Log));
        world.Next();
        Assert.Equal(2, courier.CapacityFor(Item.Log));
        Assert.Equal(0, world.RallyTicks);
        Assert.All(world.Towers, tower => Assert.False(tower.ExtendedRally));
    }

    [Fact]
    public void WarlordRallyEndsWithoutLosingExtraCargo()
    {
        var world = Yard(2);
        Wait(world, -world.Clock);
        var leader = world.Crew[0];
        var hauler = world.Crew[1];
        Learn(leader, Perk.Motivator, Perk.Chief, Perk.Warlord);
        leader.Position = world.Band;
        Wait(world, Siege.TickRate);
        Assert.Equal(4, hauler.CapacityFor(Item.Log));
        hauler.Cargo = Item.Log;
        hauler.Count = 4;
        Wait(world, Siege.TickRate * 10);
        Assert.Equal(2, hauler.CapacityFor(Item.Log));
        Assert.Equal(4, hauler.Count);
    }

    [Fact]
    public void DefenderRepairsGiveArmorAndRetaliationAndPhoenixOnlySavesOnce()
    {
        var world = Yard();
        world.Next();
        var worker = world.Crew[0];
        Learn(worker, Perk.Thorns, Perk.Fortress, Perk.Reinforced, Perk.Patch, Perk.Phoenix);
        worker.Cargo = Item.Kit;
        worker.Count = 1;
        worker.Position = world.Pads.Single(p => p.Job == Job.Gate).At;
        world.Health = 25;
        Wait(world, 1);
        Assert.Equal(70, world.Health);
        Assert.Equal(6, world.Spikes);
        Assert.Equal(15, world.GateArmor);
        Assert.True(world.GuardTicks > 0);
        Wait(world, -world.Clock);
        var knight = new Enemy(Foe.Knight, 0, 100, 0, 200) { Distance = 1, Attack = 74 };
        world.Enemies.Add(knight);
        Wait(world, 1);
        Assert.Equal(40, world.Health);
        Assert.Equal(5, world.Spikes);
        knight.Attack = 74;
        Wait(world, 1);
        Assert.Equal(0, world.Health);
    }

    [Fact]
    public void MasteryCanBeDeferredAndMilestonesOfferOnlyOwnedEvolutions()
    {
        var session = new Session(new(), seed: 19);
        Reading pad = new("Pad", "Pad", default);
        void Tap(Reading input) { session.Tick([input]); session.Tick([pad]); }
        var ok = pad with { A = true };
        for (int i = 0; i < 5; i++) Tap(ok);
        var world = Assert.IsType<Siege>(session.World);
        var worker = world.Crew.Single();
        world.Next();
        for (int tick = 0; tick < 4000 && world.Clock < Siege.Duration - 1; tick++)
        {
            world.Enemies.Clear();
            session.Tick([pad]);
        }
        foreach (var machine in world.Machines) Array.Clear(machine.Stock);
        Array.Clear(world.Reserve);
        world.Reserve[(int)Item.Log] = 73;
        for (int i = 0; i < WaveTally.Duration + 2; i++) session.Tick([pad]);
        for (int i = 0; i < 4; i++) Tap(ok);
        var hand = session.Hands[0];
        var mastery = Catalog.Perks[hand.Selected];
        Assert.Equal(Tier.Mastery, mastery.Tier);
        Tap(pad with { Info = true });
        Tap(pad with { Stick = Vector2.UnitX });
        Assert.True(hand.Inspecting);
        Assert.Equal(4, worker.Picks);
        Tap(ok);
        Assert.Contains((int)mastery.Id, session.Hands[0].Options);
        Tap(ok);
        Assert.True(worker.Has(mastery.Id));
        for (int i = 0; i < 17; i++)
        {
            Assert.Equal(Page.Cards, session.Page);
            Assert.DoesNotContain(session.Hands[0].Options, i => Catalog.Perks[i].Tier is Tier.Legendary or Tier.Evolution);
            Tap(ok);
        }
        Assert.Equal(2, worker.Masteries);
        Assert.Equal(25, worker.NextLevel);
        var options = session.Hands[0].Options.Select(i => Catalog.Perks[i]).ToArray();
        Assert.Contains(options, p => p.Tier == Tier.Legendary);
        Assert.Contains(options, p => p.Tier == Tier.Evolution);
        Assert.All(options.Where(p => p.Tier == Tier.Evolution), p => Assert.True(p.Trade is Trade path && worker.Mastered(path)));
        Tap(pad with { Start = true });
        int ticks = session.ChoiceTicks;
        Tap(pad with { Info = true });
        Assert.Same(worker.Seat, session.InspectingBuild);
        Tap(pad with { Stick = Vector2.UnitX });
        Assert.Equal(1, session.BuildIndex);
        Assert.Equal(ticks, session.ChoiceTicks);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    public void Wave25VoteAppliesOnceEvenWithoutXpAndCaptainBreaksTies(int seats, int winningIndex)
    {
        var game = new Session(new(), seed: 19);
        var idle = Enumerable.Range(0, seats).Select(i => new Reading($"Pad{i}", "Pad", default)).ToArray();
        void Tap(Func<int, Reading> input)
        {
            game.Tick(Enumerable.Range(0, seats).Select(input).ToArray());
            game.Tick(idle);
        }
        for (int i = 0; i < 5; i++) Tap(p => idle[p] with { A = true });
        var world = Assert.IsType<Siege>(game.World);
        while (world.Wave < 25) world.Next();
        for (int tick = 0; tick < 4000 && world.Clock < Siege.Duration - 1; tick++)
        {
            world.Enemies.Clear();
            game.Tick(idle);
        }
        foreach (var machine in world.Machines) Array.Clear(machine.Stock);
        Array.Clear(world.Reserve);
        for (int i = 0; i < WaveTally.Duration + 2; i++) game.Tick(idle);
        Assert.True(game.Voting);
        var ballot = game.Hands[0].Options;
        Assert.All(game.Hands.Values, hand => Assert.Equal(ballot, hand.Options));
        Tap(p => idle[p] with { Stick = p == 0 ? default : Vector2.UnitX });
        Tap(p => idle[p] with { A = true });
        Assert.False(game.Voting);
        Assert.Equal(26, world.Wave);
        Assert.True(world.IncidentTicks > 0);
        Assert.Equal(1, world.BaseRank((Perk)ballot[winningIndex]));
        Assert.Equal(1, Catalog.Perks.Sum(p => world.BaseRank(p.Id)));
        Assert.All(world.Crew, worker => Assert.Equal(0, worker.Picks));
    }
}
