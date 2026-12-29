using System.Numerics;
using GruntWork.Core;

namespace GruntWork.Tests;

public class ProgressionTests
{
    private static void Tap(Session game, Vector2 move = default, bool confirm = false, bool back = false, bool start = false)
    {
        game.Tick([new("pad", "pad", move, confirm, back, start)]);
        game.Tick([new("pad", "pad", default)]);
    }

    private static void OpenBoard(Session game)
    {
        for (int i = 0; i < 3; i++) Tap(game, Vector2.UnitY);
        Tap(game, confirm: true);
        Assert.Equal(Page.Achievements, game.Page);
    }

    private static Siege StartEndless(Session game, bool relaxed = false)
    {
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        if (relaxed)
        {
            game.Tick([new("pad", "pad", default, Setup: true)]);
            game.Tick(Idle);
            Tap(game, Vector2.UnitY);
            Tap(game, Vector2.UnitX);
            Tap(game, confirm: true);
        }
        Tap(game, start: true);
        Tap(game, confirm: true);
        Assert.Equal(Page.Yard, game.Page);
        return Assert.IsType<Siege>(game.World);
    }

    private static readonly Reading[] Idle = [new("pad", "pad", default)];

    private static void ReachHorn(Session game, Siege world)
    {
        // Isolate settlement from enemy damage, then stage inventory on the final tick.
        for (int i = 0; i < 4000 && world.Clock < Siege.Duration - 1; i++)
        {
            world.Enemies.Clear();
            game.Tick(Idle);
        }
        Assert.Equal(Siege.Duration - 1, world.Clock);
        foreach (var machine in world.Machines) Array.Clear(machine.Stock);
        Array.Clear(world.Reserve);
    }

    [Theory]
    [InlineData(Item.None, 0)]
    [InlineData(Item.Log, 1)]
    [InlineData(Item.Ore, 1)]
    [InlineData(Item.Tar, 1)]
    [InlineData(Item.Iron, 1)]
    [InlineData(Item.Arrows, 1)] // One log and one smelted ore yield two bundles.
    [InlineData(Item.Kit, 2)]
    [InlineData(Item.Oil, 2)]
    public void ExperienceCountsRawResourcesPerUnit(Item item, int cost) =>
        Assert.Equal(cost, Siege.ResourceCost(item));

    [Fact]
    public void OnlyExcessIsCollectedOnceAndTheYardWaitsForTheLastPickup()
    {
        var game = new Session(new());
        var world = StartEndless(game);
        ReachHorn(game, world);
        var rack = world.Machines.Single(m => m.Recipe.Product == Item.Arrows);
        rack.Stock[(int)Item.Log] = 3;
        rack.Stock[(int)Item.Iron] = 2;
        rack.Stock[(int)Item.Arrows] = 2;
        world.Reserve[(int)Item.Arrows] = 2;
        world.Reserve[(int)Item.Ore] = 2;
        var worker = world.Crew[0];
        worker.Cargo = Item.Log;
        worker.Count = 2;
        world.Towers[0].Ammo = 11;
        world.Traps.Enqueue(0);
        game.Tick(Idle);

        var tally = Assert.IsType<WaveTally>(game.Tally);
        Assert.Equal(7, tally.TotalXp);
        Assert.Equal(4, tally.Pickups.Count);
        var arrows = Assert.Single(tally.Pickups, p => p.Item == Item.Arrows);
        Assert.Equal(3, arrows.Count);
        Assert.Equal(world.Pads.Single(p => p.Job == Job.Output && p.Item == Item.Arrows).At, arrows.Origin);
        Assert.Equal(1, rack.Stock[(int)Item.Arrows]);
        Assert.Equal(0, world.Reserve[(int)Item.Arrows]);
        Assert.Equal(1, rack.Stock[(int)Item.Iron]);
        Assert.Equal(1, rack.Stock[(int)Item.Log]);
        Assert.Equal(1, world.Reserve[(int)Item.Ore]);
        Assert.Equal(2, worker.Count);
        Assert.Single(world.Traps);
        Assert.Equal(11, world.Towers[0].Ammo);
        Assert.Equal(2, world.PickTarget);
        Assert.Equal(1, world.Experience);
        float progress = rack.Progress;
        int score = world.Score;
        Tap(game, start: true);
        Assert.Equal(Page.Pause, game.Page);
        Assert.Equal(0, tally.Age);
        Tap(game, start: true);
        for (int i = tally.Age; i < WaveTally.Duration - 1; i++) game.Tick(Idle);
        Assert.Equal(Page.Yard, game.Page);
        Assert.Empty(game.Hands);
        Assert.Equal(Siege.Duration, world.Clock);
        Assert.Equal(progress, rack.Progress);
        Assert.Equal(score, world.Score);
        Assert.Empty(world.Events);
        game.Tick(Idle);
        Assert.Null(game.Tally);
        Assert.Equal(Page.Cards, game.Page);
        game.Tick(Idle);
        Tap(game, confirm: true);
        Assert.Equal(Page.Cards, game.Page);
        Tap(game, confirm: true);
        Assert.Equal(2, worker.Picks);
        Assert.Equal(Page.Yard, game.Page);
        Assert.Equal(2, world.Wave);
        Assert.Equal(1, world.Experience);
    }

    [Fact]
    public void PartialAndEmptyHaulsSkipCardsAndCarryXpToTheNextClear()
    {
        var game = new Session(new() { ReducedMotion = true });
        var world = StartEndless(game);
        for (int wave = 1; wave <= 3; wave++)
        {
            ReachHorn(game, world);
            if (wave == 1) world.Reserve[(int)Item.Log] = 2;
            if (wave == 3) world.Reserve[(int)Item.Kit] = 2;
            game.Tick(Idle);
            var tally = Assert.IsType<WaveTally>(game.Tally);
            Assert.Equal(wave switch { 1 => 1, 2 => 0, _ => 2 }, tally.TotalXp);
            for (int i = 0; i < WaveTally.Duration; i++) game.Tick(Idle);
            if (wave == 3) break;
            Assert.Equal(Page.Yard, game.Page);
            Assert.Equal(wave + 1, world.Wave);
            Assert.Equal(1, world.Experience);
            Assert.Equal(0, world.PickTarget);
        }
        Assert.Equal(Page.Cards, game.Page);
        Assert.Equal(1, world.PickTarget);
        Assert.Equal(0, world.Experience);
    }

    [Fact]
    public void EndlessKeepsTakingStockAndRaisesCostsInOvertime()
    {
        var game = new Session(new());
        var world = StartEndless(game);
        ReachHorn(game, world);
        world.Reserve[(int)Item.Log] = world.ExperienceRequired * 20 + 1;
        game.Tick(Idle);
        Assert.False(world.MaxLevel);
        Assert.Equal(20, world.PickTarget);
        Assert.Equal(0, world.Experience);
        for (int i = 0; i <= WaveTally.Duration; i++) game.Tick(Idle);
        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(Page.Cards, game.Page);
            Tap(game, confirm: true);
        }
        Assert.Equal(20, world.Crew[0].Picks);
        Assert.Equal(2, world.Wave);
        ReachHorn(game, world);
        world.Reserve[(int)Item.Log] = 5;
        game.Tick(Idle);
        Assert.NotNull(game.Tally);
        Assert.Equal(1, world.Reserve[(int)Item.Log]);
        Assert.Equal(21, world.PickTarget);
        Assert.Equal(1, world.Experience);
        Assert.Equal((25, 1), world.Settle(23, 8));
    }

    [Fact]
    public void LockedRewardsCannotBeEnabledAndExistingBestUnlocksMilestones()
    {
        var game = new Session(new());
        OpenBoard(game);
        Tap(game, confirm: true);
        Assert.Equal(Cheat.None, game.ActiveCheats);
        game.Settings.Best = 5;
        Tap(game, confirm: true);
        Assert.Equal(Cheat.BigNoggin, game.ActiveCheats);
        Assert.False(game.Ranked);
        Tap(game, start: true);
        Assert.Equal(Cheat.None, game.ActiveCheats);
        Assert.True(game.Ranked);
        Assert.Equal(Enum.GetValues<Cheat>().Length - 1, Achievements.All.Select(a => a.Reward).Distinct().Count());
    }

    [Theory]
    [InlineData(Cheat.InvincibleGate, Cheat.GlassFortress)]
    [InlineData(Cheat.Ogreload, Cheat.Hounds)]
    [InlineData(Cheat.UnionRules, Cheat.BottomlessPockets)]
    public void OpposingRulesReplaceEachOtherWithoutClearingCosmetics(Cheat first, Cheat second)
    {
        var combined = Achievements.Toggle(first | Cheat.BigNoggin, second);
        Assert.Equal(second | Cheat.BigNoggin, combined);
        Assert.Equal(Cheat.BigNoggin, Achievements.Toggle(combined, second));
    }

    [Theory]
    [InlineData(Cheat.None, false, true, true)]
    [InlineData(Cheat.None, true, false, false)]
    [InlineData(Cheat.BigNoggin, false, true, false)]
    [InlineData(Cheat.BigNoggin, true, false, false)]
    [InlineData(Cheat.GruntRush, false, false, false)]
    public void OnlyEligibleRunsAwardMedalsAndBankScores(Cheat cheat, bool preview, bool rewards, bool ranked)
    {
        var game = new Session(new() { Medals = cheat }, preview: preview);
        OpenBoard(game);
        if (cheat != Cheat.None)
        {
            for (int i = 0; i < Achievements.All.Count && Achievements.All[game.Cursor].Reward != cheat; i++)
                Tap(game, Vector2.UnitY);
            Tap(game, confirm: true);
        }
        Tap(game, back: true);
        var world = StartEndless(game);
        Assert.Equal(cheat, world.Cheats);
        for (int tick = 0; tick < 4000 && game.Page == Page.Yard; tick++)
        {
            foreach (var tower in world.Towers) tower.Ammo = 24;
            game.Tick([new("pad", "pad", default)]);
        }
        Assert.Equal(Page.Cards, game.Page);
        Assert.True(world.Score >= 1000);
        Assert.Equal(ranked ? world.Score : 0, game.Settings.EndlessBest);
        Assert.Equal(rewards, game.Settings.Medals.HasFlag(Cheat.LittleGrunts));
        Assert.Equal(rewards ? 1 : 0, game.Settings.Best);
        Assert.Equal(ranked, game.NewRecord);
    }

    [Fact]
    public void EveryCheatDisablesRecordsUntilTurnedOff()
    {
        var game = new Session(new() { Medals = Achievements.Known });
        OpenBoard(game);
        Tap(game, Vector2.UnitX);
        Assert.Equal(Achievements.Rows, game.Cursor);
        Tap(game, -Vector2.UnitX);
        foreach (var entry in Achievements.All)
        {
            Tap(game, confirm: true);
            Assert.Equal(entry.Reward, game.ActiveCheats);
            Assert.False(game.Ranked);
            Tap(game, confirm: true);
            Assert.True(game.Ranked);
            Tap(game, Vector2.UnitY);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StackedCosmeticsNeverOverwriteRecordsOnDefeat(bool relaxed)
    {
        var game = new Session(new()
        {
            Medals = Cheat.BigNoggin | Cheat.LittleGrunts, EndlessBest = 10, RelaxedBest = 20
        });
        OpenBoard(game);
        Tap(game, confirm: true);
        Tap(game, Vector2.UnitY);
        Tap(game, confirm: true);
        Tap(game, back: true);
        var world = StartEndless(game, relaxed);
        Assert.Equal(relaxed, world.Relaxed);
        Assert.Equal(Cheat.BigNoggin | Cheat.LittleGrunts, world.Cheats);
        LoseAfterTwoKills(game, world);
        Assert.Equal(10, game.Settings.EndlessBest);
        Assert.Equal(20, game.Settings.RelaxedBest);
        Assert.False(game.NewRecord);
    }

    private static void LoseAfterTwoKills(Session game, Siege world)
    {
        world.Enemies.Add(new(Foe.Knight, 0, 0, 0, 1));
        world.Enemies.Add(new(Foe.Ram, 0, 0, 0, 1));
        world.Enemies.Add(new(Foe.Ogre, 0, 10, 0, 500) { Distance = 1, Attack = 105 });
        for (int i = 0; i < 650 && game.Page == Page.Yard; i++) game.Tick(Idle);
        Assert.Equal(Page.Results, game.Page);
        Assert.Equal(260, world.Score);
    }

    [Fact]
    public void DefeatBanksPartialWaveAndRestartBeginsAtZero()
    {
        var game = new Session(new());
        var world = StartEndless(game);
        LoseAfterTwoKills(game, world);
        Assert.Equal(260, game.Settings.EndlessBest);
        Assert.Equal(0, game.Settings.Best);
        Tap(game);
        Tap(game, confirm: true);
        Assert.Equal(0, game.World?.Score);
        Assert.False(game.NewRecord);
        Assert.Equal(260, game.Settings.EndlessBest);
    }

    [Fact]
    public void GlassGateAndInvincibleGateHandleTheSameHitDifferently()
    {
        var team = new Party();
        team.Join("pad");
        foreach (var cheat in new[] { Cheat.GlassFortress, Cheat.InvincibleGate })
        {
            var world = new Siege(team, Mode.Endless, true, 1, cheats: cheat | Cheat.MandatoryOvertime);
            world.Next();
            Assert.Equal(cheat == Cheat.GlassFortress ? 1 : 195, world.Health);
            world.Enemies.Add(new(Foe.Knight, 0, 1, 0, 5) { Distance = 1, Attack = 74 });
            world.Tick(_ => default);
            Assert.Equal(cheat == Cheat.GlassFortress ? 0 : 195, world.Health);
        }
    }

    [Fact]
    public void DoubleTroubleDoublesGroupsWithoutDuplicatingBosses()
    {
        var team = new Party();
        team.Join("pad");
        var world = new Siege(team, Mode.Endless, false, 7,
            cheats: Cheat.DoubleTrouble | Cheat.Ogreload | Cheat.InvincibleGate);
        while (world.Wave < 5) world.Next();
        while (world.Clock < Siege.Duration - 1) world.Tick(_ => default);
        Assert.Single(world.Enemies, e => e.Type == Foe.Ram);
        Assert.Equal(4 * Catalog.Waves[4].Groups, world.Enemies.Count(e => e.Type == Foe.Ogre));
        Assert.Equal(0, world.Score);
    }

    [Fact]
    public void StackedModifiersApplyToTheFieldAndLateJoiners()
    {
        var team = new Party();
        team.Join("pad");
        var cheats = Cheat.Hounds | Cheat.DoubleTrouble | Cheat.GruntRush | Cheat.BottomlessPockets |
            Cheat.SuperGrunts | Cheat.MandatoryOvertime | Cheat.IndustrialRevolution | Cheat.UnlimitedAmmo;
        var world = new Siege(team, Mode.Endless, false, 1, cheats: cheats);
        world.Add(Assert.IsType<Seat>(team.Join("other")));
        Assert.All(world.Crew, worker =>
        {
            Assert.Equal(10, worker.Capacity);
            Assert.Equal(Catalog.Get(Perk.Boots).Cap, worker.Level(Perk.Boots));
            Assert.True(worker.Speed > 13);
        });
        Assert.False(world.NeedsCards);
        world.Tick(_ => default);
        Assert.Equal(0, world.Clock);
        Assert.Equal(1, world.Machines[0].Stock[(int)Item.Iron]);
        Assert.All(world.Enemies, enemy => Assert.Equal(Foe.Hound, enemy.Type));
        Assert.Equal(2, world.Enemies.Count);
        for (int i = 0; i < 200; i++) world.Tick(_ => default);
        Assert.All(world.Towers, tower => Assert.Equal(world.Magazine, tower.Ammo));
        Assert.Equal(Foe.Ram, world.PlanFor(25).Boss);
        Assert.Equal(Foe.King, world.PlanFor(40).Boss);
    }
}
