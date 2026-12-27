using GruntWork.Core;
using System.Numerics;

namespace GruntWork.Tests;

public class RulesTests
{
    private static Siege Solo(Mode mode = Mode.Practice, Keep map = Keep.Mudwall)
    {
        var team = new Party();
        team.Join("pad");
        return new(team, mode, false, 77, map);
    }
    private static void Wait(Siege siege, int frames)
    {
        for (int i = 0; i < frames; i++) siege.Tick(_ => default);
    }
    [Fact]
    public void ApproachingEnemiesEnterCombatOnlyAtTheScheduledTick()
    {
        var siege = Solo(Mode.Endless);
        Wait(siege, -siege.Clock - Siege.TickRate);
        var pair = siege.Approaching.Select(a => a.Unit).ToArray();
        Assert.Equal(2, pair.Length);
        Wait(siege, Siege.TickRate - 1);
        Assert.Empty(siege.Enemies);
        Assert.All(pair, enemy => Assert.Equal(0, enemy.Distance));
        Wait(siege, 1);
        Assert.Equal(0, siege.Clock);
        Assert.Equal(pair, siege.Enemies);
        Assert.All(pair, enemy => Assert.Equal(enemy.Speed, enemy.Distance));
    }

    [Fact]
    public void StartingOutfitsDistinguishSeatsWithoutChangingTalents()
    {
        var team = new Party();
        for (int i = 0; i < 6; i++) team.Join($"pad{i}");
        Assert.Equal(6, team.Members.DistinctBy(seat => seat.Look).Count());
        Assert.All(team.Members, seat => Assert.Equal(Talent.Steady, seat.Character.Talent));
    }

    [Fact]
    public void WalkInDeliveryStreamsOnlyAcceptedItemsAndAdvancesPractice()
    {
        var yard = Solo();
        var worker = yard.Crew[0];
        var tower = yard.Pads.First(p => p.Job == Job.Tower);
        worker.Position = tower.At + new Vector2(0, 55);
        worker.Cargo = Item.Arrows;
        worker.Count = 2;
        Wait(yard, 1);
        Assert.Empty(yard.Throws);
        Assert.Contains("TOWER", yard.TutorialHint);
        worker.Position = tower.At + new Vector2(0, 52);
        Wait(yard, 1);
        Assert.Equal(2, worker.Volleys);
        Assert.Equal(2, yard.Throws.Count);
        Assert.All(yard.Throws, flight => Assert.Equal(yard.Tower(tower.Side).Bow, flight.To));
        Assert.True(yard.Throws[0].Age > yard.Throws[1].Age);
        Assert.Contains("MINE", yard.TutorialHint);
        Wait(yard, 21);
        Assert.Empty(yard.Throws);
        Assert.Null(Solo(Mode.Endless).TutorialHint);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void AimedThrowUsesTowerBaseForRangeButLandsAtTheArcher(int side)
    {
        var yard = Solo();
        var tower = yard.Tower(side);
        var worker = yard.Crew[0];
        worker.Position = Archer.Dock(side) + new Vector2(0, 200);
        worker.Cargo = Item.Arrows;
        worker.Count = 1;

        yard.Tick(_ => new(-Vector2.UnitY, 0, 0, true, false, false));

        Assert.Equal(6, tower.Ammo);
        Assert.True(tower.Bow.Y < Archer.Dock(side).Y);
        Assert.Equal(tower.Bow, Assert.Single(yard.Throws).To);
        Assert.Equal(tower.Bow, Assert.Single(yard.Events, e => e.Sound == Sound.Unload).Position);
    }

    [Fact]
    public void AwardsCompareJobsAndReportTheWinningStat()
    {
        var worker = Solo().Crew[0];
        Assert.Equal("ON BREAK", CrewAward.For(worker).Title);
        worker.Restored = 30;
        worker.Volleys = 4;
        worker.Delivered = 5;
        Assert.Equal(new CrewAward("QUIVER KING", "BUNDLES", 4), CrewAward.For(worker));
        worker.Passes = 6;
        Assert.Equal(new CrewAward("TEAM PLAYER", "PASSES", 6), CrewAward.For(worker));
    }

    [Theory]
    [InlineData(Item.Arrows)]
    [InlineData(Item.Log)]
    [InlineData(Item.Kit)]
    public void CaravanAcceptsWalkAndThrow(Item item)
    {
        var yard = Solo();
        var cart = yard.Pads.Single(p => p.Job == Job.Caravan);
        var worker = yard.Crew[0];
        worker.Position = cart.At - new Vector2(100, 0);
        worker.Cargo = item;
        worker.Count = 2;
        yard.Tick(_ => new(default, 0, 0, true, false, false));
        Assert.Equal(cart.At, Assert.Single(yard.Throws).To);
        Assert.Equal(2, yard.CaravanStock(item));
        Assert.Equal(0, worker.Count);

        worker.Position = cart.At;
        worker.Cargo = item;
        worker.Count = 1;
        Wait(yard, 1);
        Assert.Equal(3, yard.CaravanStock(item));
        Assert.Equal(Item.None, worker.Cargo);
    }

    [Fact]
    public void SimultaneousLoadsKeepOverflowWithCrewUntilRemoval()
    {
        var yard = Solo();
        var cart = yard.Pads.Single(p => p.Job == Job.Caravan);
        yard.Add(new(1, "second"));
        var first = yard.Crew[0];
        first.Position = cart.At;
        first.Cargo = Item.Log;
        first.Count = 1;
        Wait(yard, 1);
        for (int i = 0; i < 2; i++)
        {
            foreach (var worker in yard.Crew)
            {
                worker.Position = cart.At;
                worker.Cargo = Item.Log;
                worker.Count = 2;
            }
            Wait(yard, 1);
        }
        Assert.Equal(6, yard.CaravanStock(Item.Log));
        Assert.Equal(3, yard.Crew.Sum(w => w.Count));
        yard.Remove(yard.Crew.Single(w => w.Count == 2).Seat);
        Assert.Equal(1, Assert.Single(yard.Crew).Count);
        Assert.Equal(2, yard.Reserve[(int)Item.Log]);
        Assert.Equal(6, yard.CaravanStock(Item.Log));
        Assert.True(yard.Accepts(cart, Item.Arrows));
    }

    [Fact]
    public void CaravanRejectsOreAndIsAbsentFromSieges()
    {
        var yard = Solo();
        var worker = yard.Crew[0];
        worker.Position = yard.Pads.Single(p => p.Job == Job.Caravan).At;
        worker.Cargo = Item.Ore;
        worker.Count = 1;
        Wait(yard, 1);
        Assert.Equal(1, worker.Count);
        Assert.Equal(0, yard.CaravanStock(Item.Ore));
        Assert.DoesNotContain(Solo(Mode.Endless).Pads, p => p.Job == Job.Caravan);
        Assert.DoesNotContain(Solo(Mode.Full).Pads, p => p.Job == Job.Caravan);
    }

    [Fact]
    public void GateUsesOneKitPerStopWithoutAcceptingDepositsOrOverhealing()
    {
        var siege = Solo();
        var w = siege.Crew[0];
        siege.Health = 95;
        w.Skills[(int)Perk.Patch] = 1;
        var gate = siege.Pads.Single(p => p.Job == Job.Gate);
        Assert.False(siege.Accepts(gate, Item.Kit));
        w.Position = gate.At;
        w.Cargo = Item.Kit;
        w.Count = 2;
        siege.Tick(_ => new(Vector2.UnitX, 0, 0, false, false, false));
        Assert.Equal(95, siege.Health);
        Wait(siege, 1);
        Assert.Equal(140, siege.Health);
        Assert.Equal(45, w.Restored);
        Assert.Single(siege.Events, fx => fx.Sound == Sound.GatePatch);
        Assert.Empty(siege.Throws);
        Wait(siege, 60);
        Assert.Equal(1, w.Count);
        siege.Tick(_ => new(-Vector2.UnitX, 0, 0, false, false, false));
        Wait(siege, 1);
        Assert.Equal(siege.MaxHealth, siege.Health);
        Assert.Equal(65, w.Restored);
        Assert.Equal(0, w.Count);
        Assert.Equal(Item.None, w.Cargo);
        siege.Tick(_ => new(Vector2.UnitX, 0, 0, false, false, false));
        w.Cargo = Item.Kit;
        w.Count = 1;
        Wait(siege, 60);
        Assert.Equal(1, w.Count);
    }
    [Fact]
    public void TrapWaitsForCrowdAndLoneAttacker()
    {
        var siege = Solo();
        var w = siege.Crew[0];
        w.Skills[(int)Perk.Fire] = 2;
        w.Position = siege.Pads.First(p => p.Job == Job.Trap).At;
        w.Cargo = Item.Oil;
        w.Count = 2;
        Wait(siege, 600);
        var enemies = siege.Enemies.ToArray();
        enemies[0].Distance = .68f;
        Wait(siege, 1);
        Assert.Equal(2, siege.Traps.Count);
        enemies[1].Distance = .68f;
        Wait(siege, 1);
        Assert.Single(siege.Traps);
        Assert.Empty(siege.Enemies);
        Assert.Equal(149, siege.FireTicks);
        Wait(siege, 150);
        siege.Enemies.Add(new(Foe.Knight, 23, 3, 0, 6) { Distance = 1 });
        Wait(siege, 1);
        Assert.Empty(siege.Traps);
        Assert.Empty(siege.Enemies);
    }
    [Fact]
    public void BossSurvivesHornAndEscalates()
    {
        var siege = Solo(Mode.Full);
        for (int i = 1; i < 5; i++) siege.Next();
        while (siege.Clock < Siege.Duration)
        {
            siege.Enemies.RemoveAll(e => !e.Boss);
            foreach (var boss in siege.Enemies) boss.Distance = 0;
            Wait(siege, 1);
        }
        Assert.False(siege.Cleared);
        var ram = Assert.Single(siege.Enemies);
        Assert.Equal(Foe.Ram, ram.Type);
        Wait(siege, 240);
        Assert.True(siege.Enraged);
        ram.Distance = 1;
        Wait(siege, 27);
        Assert.Equal(160 - 23 * 3, siege.Health);
        ram.Life = 1;
        siege.Tower(1).Load(24, 0);
        Wait(siege, 16);
        Assert.True(siege.Cleared);
    }
    [Fact]
    public void GatheringUpgradesStackWithinCapacity()
    {
        var siege = Solo();
        var w = siege.Crew[0];
        w.Skills[(int)Perk.Back] = 3;
        w.Skills[(int)Perk.Lumber] = 2;
        w.Position = siege.Pads.First(p => p.Item == Item.Log).At;
        Wait(siege, 38);
        Assert.Equal(3, w.Count);
        Wait(siege, 38);
        Assert.Equal(5, w.Count);
    }
    [Fact]
    public void TowerLimitsAndSurplus()
    {
        var siege = Solo();
        var w = siege.Crew[0];
        w.Position = siege.Pads.First(p => p.Job == Job.Tower).At;
        var tower = siege.Tower(-1);
        for (int i = 0; i < 3; i++) tower.Load(24, 0);
        w.Count = 2;
        w.Cargo = Item.Arrows;
        Wait(siege, 120);
        Assert.Equal(1, w.Count);
        Assert.Equal(24, tower.Ammo);
        Assert.Equal(4, tower.Charge);
        Assert.False(siege.Accepts(siege.Pads.First(p => p.Side == -1), Item.Arrows));
        Assert.True(siege.Accepts(siege.Pads.First(p => p.Side == 1), Item.Arrows));
    }
    [Fact]
    public void PracticeNeverLoses()
    {
        var siege = Solo();
        Wait(siege, 7500);
        Assert.Equal(1, siege.Health);
        Assert.Equal(1, siege.Wave);
    }
    [Fact]
    public void CaptainAndSeededTies()
    {
        int[] votes = [1, 1, 2, 2, 0];
        Assert.Equal(2, Session.Winner(votes, 2, new(1)));
        int tie = Session.Winner(votes, 0, new(22));
        Assert.InRange(tie, 1, 2);
        Assert.Equal(tie, Session.Winner(votes, 0, new(22)));
    }
    [Fact]
    public void SaveBackupAndRewards()
    {
        string root = Directory.CreateTempSubdirectory("grunt-test").FullName;
        try
        {
            var store = new SaveFile(root);
            var options = store.Load();
            Assert.True(options.Reward(5));
            Assert.False(options.Reward(4));
            Assert.False(options.Reward(5));
            Assert.Equal(7, options.Hats);
            options.Profiles[3] = new(4, 6, 1, 2);
            options.Medals = Cheat.BigNoggin | Cheat.GiantGoods;
            options.EndlessBest = 5432;
            options.RelaxedBest = 8765;
            Assert.True(store.Write(options));
            options.Volume = 1;
            options.MusicVolume = 9;
            Assert.True(store.Write(options));
            Assert.Equal(1, store.Load().Volume);
            Assert.Equal(9, store.Load().MusicVolume);
            File.WriteAllText(Path.Combine(root, "save.json"), "{");
            Assert.Equal(5, store.Load().Best);
            Assert.Equal(options.Medals, store.Load().Medals);
            Assert.Equal(5432, store.Load().EndlessBest);
            Assert.Equal(8765, store.Load().RelaxedBest);
            Assert.Equal(options.Profiles[3], store.Load().Profiles[3]);
            File.WriteAllText(Path.Combine(root, "save.json.bak"), """{"Profiles":null}""");
            Assert.Equal(0, store.Load().Best);
        }
        finally { Directory.Delete(root, true); }
    }
    [Fact]
    public void StockConservedWithSixWorkers()
    {
        var siege = Solo();
        for (int i = 1; i < 6; i++) siege.Add(new(i, "seat" + i));
        int Units(Item item) => item is Item.Kit or Item.Oil ? 2 : 1;
        // With default perks a pair of ingredients produces two arrow bundles or one kit or oil.
        int Stock()
        {
            int units = siege.Crew.Sum(w => w.Count * Units(w.Cargo) + w.Volleys + 2 * (w.Oil + w.KitsUsed));
            foreach (var item in Enum.GetValues<Item>())
                units += Units(item) * (siege.Reserve[(int)item] + siege.CaravanStock(item)
                    + siege.Machines.Sum(m => m.Stock[(int)item]));
            return units;
        }
        int initial = Stock();
        var random = new Random(39);
        var pads = siege.Pads.Where(p => p.Job != Job.Gate).ToArray();
        for (int turn = 0; turn < 250; turn++)
        {
            foreach (var worker in siege.Crew) worker.Position = pads[random.Next(pads.Length)].At;
            Wait(siege, 55);
            Assert.Equal(initial + siege.Crew.Sum(w => w.Gathered), Stock());
        }
    }
    [Theory]
    [InlineData(Keep.Frostfang, 415, 456, .16f)]
    [InlineData(Keep.Bogkeep, 682, 478, .62f)]
    public void PaintedHazardsMatchMovementAndLeaveDryGroundClear(Keep map, int x, int y, float motion)
    {
        var siege = Solo(map: map);
        var worker = Assert.Single(siege.Crew);
        worker.Position = new(x, y);
        Assert.True(siege.OnHazard(worker.Position));
        siege.Tick(_ => new(Vector2.UnitX, 0, 0, false, false, false));
        Assert.Equal(motion, worker.Motion.X, 3);
        siege.Tick(_ => default);
        Assert.Equal(map == Keep.Frostfang, worker.Motion.X > 0);

        worker.Position = new(x + 165, y);
        Assert.False(siege.OnHazard(worker.Position));
        siege.Tick(_ => new(Vector2.UnitX, 0, 0, false, false, false));
        Assert.Equal(Vector2.UnitX, worker.Motion);
    }

    [Theory]
    [InlineData(Keep.Mudwall)]
    [InlineData(Keep.Frostfang)]
    [InlineData(Keep.Bogkeep)]
    public void ReachAllPadsByWalking(Keep map)
    {
        var siege = Solo(map: map);
        var w = siege.Crew[0];
        // Traverse a grid using the real movement and collision rules.
        var pending = new Queue<Vector2>();
        var visited = new HashSet<(int, int)>();
        var pads = siege.Pads.ToList();
        pending.Enqueue(w.Position);
        Vector2[] moves = [Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY];
        while (pending.Count > 0 && pads.Count > 0)
        {
            var point = pending.Dequeue();
            if (!visited.Add(((int)point.X / 20, (int)point.Y / 20))) continue;
            pads.RemoveAll(p => Vector2.Distance(point, p.At) < 25);
            foreach (var move in moves)
            {
                w.Position = point;
                w.Motion = Vector2.Zero;
                for (int i = 0; i < 4; i++) siege.Tick(_ => new(move, 0, 0, false, false, false));
                pending.Enqueue(w.Position);
            }
        }
        Assert.Empty(pads);
    }
}
