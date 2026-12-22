using System.Numerics;
using GruntWork.Core;

namespace GruntWork.Tests;

public class RecruitTests
{
    private static Session Lobby(int index, int best = 0)
    {
        var game = new Session(new() { Best = best });
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        for (int i = 0; i < index; i++) Tap(game, right: true);
        Tap(game, start: true);
        if (game.AllReady) Tap(game, confirm: true);
        return game;
    }

    private static void Tap(Session game, bool confirm = false, bool right = false, bool start = false)
    {
        game.Tick([new("WASD", "WASD", right ? Vector2.UnitX : default, confirm, Start: start)]);
        game.Tick([new("WASD", "WASD", default)]);
    }

    [Fact]
    public void GalleryPreviewsLockedRecruitsAndHiresUnlockedOnes()
    {
        var game = new Session(new());
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        game.Tick([new("WASD", "WASD", Vector2.UnitY)]);
        game.Tick([new("WASD", "WASD", default)]);
        Tap(game, confirm: true);
        Assert.NotNull(game.Browsing);
        Assert.Equal(0, game.Team.Captain?.RecruitIndex);
        game.Tick([new("WASD", "WASD", -Vector2.UnitY)]);
        Tap(game, right: true);
        Tap(game, confirm: true);
        Assert.Null(game.Browsing);
        Assert.Equal(Talent.Cute, game.Team.Captain?.Character.Talent);
    }

    [Fact]
    public void EveryRecruitUsesExistingBestAndStartsWithNoPaidPicks()
    {
        Assert.Equal(Roster.All.Length, Roster.All.DistinctBy(r => r.Talent).Count());
        for (int i = 0; i < Roster.All.Length; i++)
        {
            var recruit = Roster.All[i];
            if (recruit.Wave > 0) Assert.Equal(Page.Lobby, Lobby(i, recruit.Wave - 1).Page);
            var session = Lobby(i, recruit.Wave);
            Assert.True(recruit.Look.Valid && recruit.Look.Hat < session.Settings.Hats);
            var worker = Assert.Single(Assert.IsType<Siege>(session.World).Crew);
            Assert.Equal(recruit, worker.Character);
            Assert.Equal(0, worker.Picks);
        }
    }

    [Fact]
    public void CuteGiftsStockAndSpeedyStumblesWithoutDeletingCargo()
    {
        var cute = Assert.IsType<Siege>(Lobby(1).World);
        for (int i = 0; i < 15 * Siege.TickRate; i++) cute.Tick(_ => default);
        Assert.Equal(1, cute.Reserve.Sum());
        var speedy = Assert.IsType<Siege>(Lobby(2).World);
        var zip = speedy.Crew[0];
        Assert.True(zip.Speed > cute.Crew[0].Speed);
        zip.Cargo = Item.Oil;
        zip.Count = 1;
        for (int i = 0; i < 3000 && zip.Stumble == 0; i++)
            speedy.Tick(_ => new(Vector2.UnitX, 0, 0, false, false, false));
        Assert.True(zip.Stumble > 0);
        Assert.Equal(1, zip.Count);
    }

    [Fact]
    public void CarriedOreSmeltsInFiveSeconds()
    {
        var world = Assert.IsType<Siege>(Lobby(15, 8).World);
        var worker = world.Crew[0];
        worker.Cargo = Item.Ore;
        worker.Count = 2;
        for (int i = 1; i < 5 * Siege.TickRate; i++) world.Tick(_ => default);
        Assert.Equal(Item.Ore, worker.Cargo);
        world.Tick(_ => default);
        Assert.Equal(Item.Iron, worker.Cargo);
        Assert.Equal(2, worker.Count);
    }

    [Fact]
    public void SapperDisruptsForgeAndStaffingClearsItFaster()
    {
        var world = Assert.IsType<Siege>(Lobby(0).World);
        while (world.Clock < 0) world.Tick(_ => default);
        world.Enemies.Add(new(Foe.Sapper, 130, 5, 0, 3) { Distance = 1, Attack = 74 });
        world.Tick(_ => default);
        var forge = world.Machines[0];
        Assert.Equal(2 * Siege.TickRate, forge.Jammed);
        world.Crew[0].Position = world.Pads.Single(p => p.Job == Job.Work && p.Machine == forge).At;
        world.Tick(_ => default);
        Assert.Equal(2 * Siege.TickRate - 5, forge.Jammed);
    }

    [Fact]
    public void TossRespectsSpaceAndCanLoadTower()
    {
        var world = Assert.IsType<Siege>(Lobby(0).World);
        world.Add(new(1, "ARROWS"));
        var sender = world.Crew[0];
        var other = world.Crew[1];
        sender.Position = new(430, 424);
        other.Position = new(330, 424);
        sender.Cargo = other.Cargo = Item.Arrows;
        sender.Count = 2;
        other.Count = 1;
        void Send() => world.Tick(s => new(default, 0, 0, s.Number == 0, false, false));
        Send();
        Assert.Equal(2, other.Count);
        Assert.Equal(1, sender.Count);
        Send();
        Assert.Equal(0, sender.Count);
        Assert.Equal(1, sender.Volleys);
        Assert.Equal(6, world.Towers[0].Ammo);
    }
}
