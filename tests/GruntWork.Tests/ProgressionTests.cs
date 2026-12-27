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

    private static Siege StartEndless(Session game)
    {
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        Tap(game, start: true);
        Tap(game, confirm: true);
        Assert.Equal(Page.Yard, game.Page);
        return Assert.IsType<Siege>(game.World);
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
        Assert.True(game.Ranked);
        Tap(game, start: true);
        Assert.Equal(Cheat.None, game.ActiveCheats);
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
    [InlineData(Cheat.BigNoggin, false, true)]
    [InlineData(Cheat.BigNoggin, true, false)]
    [InlineData(Cheat.GruntRush, false, false)]
    public void OnlyEligibleRunsAwardMedalsAndBankScores(Cheat cheat, bool preview, bool ranked)
    {
        var game = new Session(new() { Medals = cheat }, preview: preview);
        OpenBoard(game);
        for (int i = 0; i < Achievements.All.Count && Achievements.All[game.Cursor].Reward != cheat; i++)
            Tap(game, Vector2.UnitY);
        Tap(game, confirm: true);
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
        Assert.Equal(ranked, game.Settings.Medals.HasFlag(Cheat.LittleGrunts));
        Assert.Equal(ranked ? 1 : 0, game.Settings.Best);
        Assert.Equal(ranked, game.NewRecord);
    }

    [Fact]
    public void DefeatBanksPartialWaveAndRestartBeginsAtZero()
    {
        var game = new Session(new());
        var world = StartEndless(game);
        world.Enemies.Add(new(Foe.Knight, 0, 0, 0, 1));
        world.Enemies.Add(new(Foe.Ram, 0, 0, 0, 1));
        world.Enemies.Add(new(Foe.Ogre, 0, 10, 0, 500) { Distance = 1, Attack = 105 });
        for (int i = 0; i < 650 && game.Page == Page.Yard; i++) game.Tick([new("pad", "pad", default)]);
        Assert.Equal(Page.Results, game.Page);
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
            Assert.Equal(3, worker.Level(Perk.Boots));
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
