using System.Numerics;
using GruntWork.Core;

namespace GruntWork.Tests;

public class SeatTests
{
    private readonly Session game = new(new());
    private Reading[] devices = [];
    private void Seats(int count)
    {
        string[] names = ["P0", "P2", "P5", "P9", "WASD", "ARROWS"];
        devices = names.Take(count).Select(id => new Reading(id, id, default)).ToArray();
        Press(0);
        game.Tick(devices.Select(d => d with { A = true }).ToArray());
        game.Tick(devices);
        Press(0);
        for (int i = 0; i < count; i++) Press(i, true);
        Assert.True(game.AllReady);
        Assert.Equal(Page.Lobby, game.Page);
        Press(0);
        Assert.Equal(Page.Yard, game.Page);
        Assert.Equal(count, game.Team.Members.Count);
    }
    private void Press(int index, bool start = false, bool back = false, bool setup = false)
    {
        var keys = devices.ToArray();
        keys[index] = keys[index] with { A = !start && !back && !setup, Start = start, B = back, Setup = setup };
        game.Tick(keys);
        game.Tick(devices);
    }
    [Fact]
    public void CaptainCanSwitchModesFromTavernAndReadyLobbyWithoutReseating()
    {
        devices = [new("P0", "P0", default), new("P2", "P2", default)];
        void Navigate(int index, Vector2 move = default, bool setup = false)
        {
            var keys = devices.ToArray();
            keys[index] = keys[index] with { Stick = move, Setup = setup };
            game.Tick(keys);
            game.Tick(devices);
        }
        Press(0);
        Press(0);
        Press(1);
        var crew = game.Team.Members.ToArray();
        Navigate(1, setup: true);
        Assert.Equal(Page.Tavern, game.Page);
        Navigate(0, setup: true);
        Assert.Equal(Page.Title, game.Page);
        Navigate(0, Vector2.UnitY);
        Press(0);
        Assert.Equal(Mode.Full, game.Mode);
        Press(0);
        Press(0);
        Press(1);
        Assert.True(game.AllReady);
        Navigate(0, setup: true);
        Navigate(0, -Vector2.UnitY);
        Press(0);
        Assert.Equal(Page.Title, game.Page);
        Assert.Equal(crew, game.Team.Members);
        Assert.Same(crew[0], game.Team.Captain);
        Assert.All(crew, seat =>
        {
            Assert.False(seat.Ready);
            Assert.Equal(LobbyPanel.Browse, seat.Panel);
        });
    }

    [Fact]
    public void PhoneCaptainCanAssembleAndReturnWithoutLosingSeats()
    {
        devices = [new("Phone 1", "Phone 1", default), new("WASD", "WASD", default)];
        Press(1);
        Assert.Equal(Page.Tavern, game.Page);
        Assert.Empty(game.Team.Members);
        Press(0);
        Press(1);
        Press(1);
        Assert.Equal(Page.Tavern, game.Page);
        Assert.Equal("Phone 1", game.Team.Captain?.Device);
        Press(0);
        Assert.Equal(Page.Lobby, game.Page);
        Press(1);
        Assert.True(game.Team.Members[1].Ready);
        Press(0, back: true);
        Assert.Equal(Page.Tavern, game.Page);
        Assert.Equal(2, game.Team.Members.Count);
        Assert.All(game.Team.Members, seat => Assert.False(seat.Ready));
    }

    [Fact]
    public void ReadySeatsCanReopenAndOnlyCaptainCanBegin()
    {
        devices = [new("WASD", "WASD", default), new("ARROWS", "ARROWS", default)];
        Press(0);
        Press(0);
        Press(1);
        Press(0, true);
        Press(0);
        Assert.True(game.Team.Captain?.Ready);
        Assert.False(game.AllReady);
        Press(1, true);
        Press(1);
        Assert.Equal(Page.Lobby, game.Page);
        Press(1, back: true);
        Assert.False(game.AllReady);
        Assert.Equal(2, game.Team.Members.Count);
        Press(1, true);
        Press(0);
        Assert.Equal(Page.Yard, game.Page);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void SparseJoinsAndPause(int n)
    {
        Seats(n);
        var world = Assert.IsType<Siege>(game.World);
        int clock = world.Clock;
        Press(n - 1, true);
        Assert.Equal(Page.Pause, game.Page);
        Press(n - 1, true);
        if (n > 1) Assert.Equal(clock, world.Clock);
        if (n > 1) Press(0, true);
        Assert.Equal(Page.Yard, game.Page);
        game.Blur();
        Assert.Equal(Page.Pause, game.Page);
    }
    [Fact]
    public void FivePadsMoveIndependentlyAndCannotDoubleJoin()
    {
        var check = new Session(new(), true);
        var pads = new[] { "P0", "P3", "P6", "P7", "P12" }.Select(id => new Reading(id, id, default, true)).ToArray();
        check.Tick(pads);
        check.Tick(pads);
        Assert.Equal(5, check.Team.Members.Count);
        Assert.Null(check.Team.Join("P3"));
        var before = check.Team.Members.Select(s => s.Position).ToArray();
        check.Tick(pads.Select((p, i) => p with { Stick = new(i % 2 == 0 ? 1 : -1, 0) }).ToArray());
        for (int i = 0; i < 5; i++) Assert.Equal(before[i].X + (i % 2 == 0 ? 5 : -5), check.Team.Members[i].Position.X);
        check.Team.Pass();
        Assert.Equal("P3", check.Team.Captain?.Device);
    }
    [Fact]
    public void OnlyRequesterCanConfirmDropOutAndLastPlayerCannotLeave()
    {
        Seats(2);
        var world = Assert.IsType<Siege>(game.World);
        var runner = world.Crew[1];
        runner.Cargo = Item.Iron;
        runner.Count = 2;
        Press(1, start: true);
        Press(1, setup: true);
        Press(0);
        Assert.Same(runner.Seat, game.Leaving);
        Press(1, back: true);
        Assert.Null(game.Leaving);
        Assert.Equal(2, world.Crew.Count);
        Press(1, setup: true);
        Press(1);
        Assert.Equal(Page.Pause, game.Page);
        Assert.Equal(2, world.Reserve[(int)Item.Iron]);
        Assert.Same(Assert.Single(game.Team.Members), Assert.Single(world.Crew).Seat);
        Press(0, setup: true);
        Assert.Null(game.Leaving);
        Press(0, start: true);
        Assert.Equal(Page.Yard, game.Page);
    }

    [Fact]
    public void LeavingCaptainHandsOffThePausedRun()
    {
        Seats(3);
        Press(0, start: true);
        Press(0, setup: true);
        Press(0);
        Assert.Equal("P2", game.Team.Captain?.Device);
        Assert.Equal(Page.Pause, game.Page);
        Press(1, start: true);
        Assert.Equal(Page.Yard, game.Page);
    }

    [Fact]
    public void ReclaimAndAbandon()
    {
        Seats(4);
        var world = Assert.IsType<Siege>(game.World);
        var w = world.Crew[0];
        w.Cargo = Item.Iron;
        w.Count = 2;
        w.Skills[0] = 1;
        devices = devices[1..];
        game.Tick(devices);
        Assert.Equal(Page.Recovery, game.Page);
        Assert.False(game.Team.Reclaim(devices[0].Id, w.Seat));
        devices = [.. devices, new("P8", "other", default)];
        Press(3);
        Assert.Equal("P8", w.Seat.Device);
        Assert.Equal(3, w.Capacity);
        Assert.Equal(2, w.Count);
        devices = devices[..3];
        game.Tick(devices);
        game.Tick(devices);
        Press(0, true);
        Assert.Equal(Page.Yard, game.Page);
        Assert.Equal(2, world.Reserve[(int)Item.Iron]);
        Assert.Equal("P2", game.Team.Captain?.Device);
        Assert.Equal(3, world.Crew.Count);
    }
    [Fact]
    public void NeutralEdgesRepeatAndAnalog()
    {
        var controls = new Controls();
        var raw = new Reading("A", "pad", Vector2.UnitY, true);
        controls.Sample([raw], .18f);
        Assert.True(controls.Frame["A"].A);
        controls.Sample([raw], .18f);
        Assert.False(controls.Frame["A"].Active);
        for (int i = 0; i < 22; i++) controls.Sample([raw], .18f);
        Assert.Equal(1, controls.Frame["A"].Y);
        controls.Guard();
        for (int i = 0; i < 100; i++) controls.Sample([raw], .18f);
        Assert.Equal(default, controls.Frame["A"]);
        Assert.Equal(1, Controls.Radial(Vector2.One, .2f).Length(), 4);
        Assert.Equal(.5f, Controls.Radial(new(.6f, 0), .2f).X, 4);
        Assert.Equal(Vector2.Zero, Controls.Radial(new(.18f, 0), .2f));
    }
    [Fact]
    public void LateSeatsAndSixChoices()
    {
        Seats(5);
        var world = Assert.IsType<Siege>(game.World);
        for (int wave = 1; wave <= 2; wave++)
        {
            world.Reserve[(int)Item.Log] = world.ExperienceRequired + 1;
            // Isolate menu transitions from combat. The separate playthrough never stages ammo.
            while (game.Page == Page.Yard)
            {
                foreach (var tower in world.Towers)
                {
                    if (tower.Ammo == 0) tower.Load(24, 0);
                    var runner = world.Crew[tower.Side < 0 ? 0 : 1];
                    runner.Position = runner.HasWater ? tower.Building.Position : world.Well;
                }
                game.Tick(devices);
            }
            Assert.Equal(Page.Cards, game.Page);
            game.Tick(devices);
            if (wave == 1) { game.Tick(devices.Select(d => d with { A = true }).ToArray()); game.Tick(devices); }
        }
        devices = [.. devices, new("ARROWS", "arrows", default)];
        Press(5);
        int ticks = game.ChoiceTicks;
        Press(0, true);
        for (int i = 0; i < 90; i++) game.Tick(devices);
        Assert.Equal(ticks, game.ChoiceTicks);
        Press(0, true);
        var hands = game.Hands.Values.ToArray();
        game.Tick(devices.Select((d, i) => d with { Stick = new(i % 3 - 1, 0), A = true }).ToArray());
        Assert.All(hands, h => Assert.True(h.Locked));
        Assert.Equal(3, hands.Select(h => h.Cursor).Distinct().Count());
        Assert.Single(game.Hands);
        game.Tick(devices);
        Assert.Equal(Page.Cards, game.Page);
        devices = devices[..5];
        game.Tick(devices);
        game.Tick(devices);
        Press(0, true);
        for (int i = 0; i < 1200; i++) game.Tick(devices);
        Assert.Equal(3, world.Wave);
        Assert.All(world.Crew, w => Assert.Equal(2, w.Picks));
        Assert.Equal(2, world.PickTarget);
    }
    [Fact]
    public void RestartClearsPerksAndCargo()
    {
        Seats(1);
        var old = Assert.IsType<Siege>(game.World);
        old.Crew[0].Skills[0] = 2;
        old.Crew[0].Cargo = Item.Tar;
        old.Crew[0].Count = 1;
        for (int i = 0; i < 3601; i++) game.Tick(devices);
        Assert.Equal(Page.Results, game.Page);
        Press(0);
        var fresh = Assert.IsType<Siege>(game.World);
        Assert.NotSame(old, fresh);
        Assert.Same(old.Crew[0].Seat, fresh.Crew[0].Seat);
        Assert.Equal(0, fresh.Crew[0].Picks);
        Assert.Equal(Item.None, fresh.Crew[0].Cargo);
        Assert.Equal(fresh.MaxHealth, fresh.Health);
    }
}
