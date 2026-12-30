using System.Numerics;
using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class RecruitTests
{
    private static Session Lobby(int index, int best = 0)
    {
        var game = new Session(new() { Best = best });
        Tap(game, confirm: true);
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
    public void OutfitsStayDistinctEvenWhenPlayersMatchColours()
    {
        Assert.Equal(Roster.All.Length, Roster.All.DistinctBy(r => (r.Look.Hat, r.Look.Trinket)).Count());
        var game = new Session(new());
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        Tap(game, confirm: true);
        Tap(game, right: true);
        var seat = Assert.Single(game.Team.Members);
        Assert.Equal(Talent.Cute, seat.Character.Talent);
        Assert.Equal(3, seat.Look.Hat); // Duck
        game.Tick([new("WASD", "WASD", default, Customize: true)]);
        Tap(game);
        game.Tick([new("WASD", "WASD", -Vector2.UnitY)]);
        Tap(game, right: true);
        Tap(game);
        game.Tick([new("WASD", "WASD", Vector2.UnitY)]);
        Tap(game, right: true);
        Tap(game);
        game.Tick([new("WASD", "WASD", Vector2.UnitY)]);
        Tap(game, right: true);
        Tap(game, confirm: true);
        Assert.Equal(seat.Character.Look with { Skin = 1, Coat = 1 }, seat.Look);
        Assert.Equal(seat.Look, game.Settings.Profiles[0]);
    }

    [Fact]
    public void PlayersBrowseAndCustomizeIndependently()
    {
        var game = new Session(new());
        Tap(game, confirm: true);
        Reading first = new("WASD", "WASD", default);
        Reading second = new("ARROWS", "ARROWS", default);
        void Step(Reading a, Reading b)
        {
            game.Tick([a, b]);
            game.Tick([first, second]);
        }
        Step(first with { A = true }, second with { A = true });
        Step(first with { A = true }, second);
        Step(first with { Stick = Vector2.UnitY }, second with { Stick = Vector2.UnitX });
        Step(first with { A = true }, second with { Customize = true });
        var captain = game.Team.Members[0];
        var pip = game.Team.Members[1];
        Assert.Equal(Roster.Columns, captain.RecruitIndex);
        Assert.False(captain.Ready);
        Assert.Equal(Talent.Cute, pip.Character.Talent);
        Step(first with { Stick = -Vector2.UnitY }, second with { Stick = Vector2.UnitX });
        Assert.NotEqual(pip.Look, pip.Draft);
        Step(first with { A = true }, second with { B = true });
        Assert.True(captain.Ready);
        Assert.Equal(pip.Character.Look, pip.Look);
        Assert.Equal(LobbyPanel.Browse, pip.Panel);
        Assert.False(game.Dirty);
    }

    [Fact]
    public void EveryRecruitHasTwoIllustratedHintsAndKeepsSpeedTradeoffsVisible()
    {
        foreach (var recruit in Roster.All)
        {
            var guide = RecruitGuide.For(recruit);
            Assert.NotEmpty(guide.Role.Text);
            Assert.NotEmpty(guide.First.Text);
            Assert.NotEmpty(guide.Second.Text);
            Assert.NotEqual(guide.First.Icon, guide.Second.Icon);
            if (recruit.Pace < 1) Assert.Contains("slower", guide.Second.Text);
            if (recruit.Talent == Talent.Speedy) Assert.Equal(RecruitIcon.Warning, guide.Second.Icon);
            else if (recruit.Pace > 1) Assert.Contains("faster", guide.Second.Text);
        }
    }

    [Fact]
    public void LockedChoicesHideInfoAndConfirmingClosesDetailsBeforeShowingReady()
    {
        var game = new Session(new());
        var pad = new Reading("Pad", "Pad", default);
        void Press(Reading input)
        {
            game.Tick([input]);
            game.Tick([pad]);
        }
        for (int i = 0; i < 3; i++) Press(pad with { A = true });
        var seat = Assert.Single(game.Team.Members);
        Press(pad with { Info = true });
        Assert.True(seat.Inspecting);
        Press(pad with { Stick = Vector2.UnitY });
        Assert.True(seat.Character.Wave > game.Settings.Best);
        Assert.False(seat.Inspecting);
        Press(pad with { Info = true });
        Assert.False(seat.Inspecting);

        Press(pad with { Stick = -Vector2.UnitY });
        Press(pad with { Info = true });
        Assert.True(seat.Inspecting);
        Press(pad with { A = true });
        Assert.True(seat.Ready);
        Assert.False(seat.Inspecting);
        Press(pad with { B = true });
        Assert.False(seat.Ready);
        Assert.Equal(Page.Lobby, game.Page);
    }

    [Fact]
    public void EveryRecruitUsesExistingBestAndStartsWithNoPaidPicks()
    {
        Assert.Equal(30, Roster.All.Length);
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
        Assert.Contains("5 seconds", worker.AbilityDetail);
        Assert.Null(worker.SignatureUpgrade);
        worker.Skills[(int)Perk.Smelt] = 1;
        Assert.Equal(Perk.Smelt, worker.SignatureUpgrade?.Id);
        Assert.Contains("3 seconds", worker.AbilityDetail);
        worker.Skills[(int)Perk.Furnace] = 1;
        Assert.Equal(Perk.Furnace, worker.SignatureUpgrade?.Id);
        Assert.Contains("immediately", worker.AbilityDetail);
    }

    [Fact]
    public void SapperJamCountsDownRegardlessOfWorkerPosition()
    {
        var world = Assert.IsType<Siege>(Lobby(0).World);
        while (world.Clock < 0) world.Tick(_ => default);
        world.Enemies.Add(new(Foe.Sapper, 130, 5, 0, 3) { Distance = 1, Attack = 74 });
        world.Tick(_ => default);
        var forge = world.Machines[0];
        Assert.Equal(2 * Siege.TickRate, forge.Jammed);
        world.Crew[0].Position = forge.Building.Position + new System.Numerics.Vector2(0, 60);
        world.Tick(_ => default);
        Assert.Equal(2 * Siege.TickRate - 1, forge.Jammed);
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
