using GruntWork.Core;
using GruntWork.Game;
using System.Numerics;
using Xunit.Abstractions;

namespace GruntWork.Tests;

public class SoloTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(Keep.Mudwall)]
    [InlineData(Keep.Frostfang)]
    [InlineData(Keep.Bogkeep)]
    public void SoloRunnerCanEarnBothEncoresWithOpeningStock(Keep map)
    {
        var party = new Party();
        party.Join("WASD");
        var yard = new Siege(party, Mode.Full, false, 19, map);
        var runner = Assert.Single(yard.Crew);
        var rack = yard.Pads.Single(p => p.Job == Job.Output && p.Item == Item.Arrows);
        int near = rack.At.X > 640 ? 1 : -1;

        void Walk(Vector2 target)
        {
            for (int tick = 0; tick < 150; tick++)
            {
                var delta = target - runner.Position;
                if (delta.Length() < 10) return;
                yard.Tick(_ => new(Vector2.Normalize(delta), 0, 0, false, false, false));
            }
            Assert.Fail($"Could not reach {target} from {runner.Position}");
        }

        Walk(yard.Band);
        int ticksToRally = Siege.RallyCost - yard.Clock;
        for (int tick = 0; tick < ticksToRally; tick++) yard.Tick(_ => default);
        Assert.Equal(Siege.RallyDuration, yard.RallyTicks);
        foreach (int side in new[] { near, -near })
        {
            Walk(rack.At);
            for (int tick = 0; tick < 20 && runner.Count == 0; tick++) yard.Tick(_ => default);
            Assert.Equal(Item.Arrows, runner.Cargo);
            // Cross below the near tower's delivery radius before joining the upper road.
            if (side != near) Walk(new(map == Keep.Bogkeep ? 800 : rack.At.X, 308));
            Walk(Archer.Dock(side));
            Assert.True(yard.Tower(side).ExtendedRally);
        }
        output.WriteLine($"{map}: both towers supplied with {yard.RallySeconds}s left");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneKeyboardRunner(bool relaxed)
    {
        var game = new Session(new(), seed: 48);
        void Send(Vector2 move = default, bool a = false, bool start = false) =>
            game.Tick([new("WASD", "WASD", move, a, false, start)]);
        void Tap(bool start = false) { Send(default, !start, start); Send(); }
        Tap();
        Tap();
        Tap();
        if (relaxed)
        {
            game.Tick([new("WASD", "WASD", default, Setup: true)]);
            Send();
            Send(Vector2.UnitY); Send();
            Send(Vector2.UnitX); Send();
            Tap();
        }
        Tap(true);
        Tap();
        var siege = Assert.IsType<Siege>(game.World);
        Assert.Equal(relaxed, siege.Relaxed);
        var player = Assert.Single(siege.Crew);
        (Vector2 At, int Take)[] stops = [
            (new(719,386),2),(new(905,266),0),
            (new(760,322),-1),(new(719,386),2),(new(719,310),-1),(new(375,266),0),
            (new(114,596),2),(new(561,386),0),
            (new(584,507),-1),(new(1012,484),-1),(new(1160,596),2),(new(915,566),0),
            (new(909,646),-1),(new(752,645),-1),(new(757,566),2),(new(550,513),-1),
            (new(561,386),0),(new(561,477),-1),(new(719,477),-1)
        ];
        int current = 0, wait = 0;
        for (int frame = 0; frame < 24000 && game.Page != Page.Results && siege.Wave <= 5; frame++)
        {
            if (game.Page == Page.Cards) { Send(); Tap(); continue; }
            if (Playback.FightFire(siege, player) is Vector2 rescue)
            {
                Send(rescue);
                continue;
            }
            var stop = stops[current];
            var move = stop.At - player.Position;
            if (move.Length() > 10) Send(Vector2.Normalize(move));
            else
            {
                Send();
                if (player.Repairing != null) continue;
                if (stop.Take < 0 || (stop.Take == 0 ? player.Count == 0 : player.Count >= stop.Take) || ++wait > 118)
                {
                    current = (current + 1) % stops.Length;
                    wait = 0;
                }
            }
            if (siege.Clock == 0) output.WriteLine($"Wave {siege.Wave} HP {siege.Health} bundles {player.Volleys}");
        }
        output.WriteLine($"Route {current} at {player.Position} HP {siege.Health} bundles {player.Volleys}");
        Assert.Equal(Page.Yard, game.Page);
        Assert.Equal(6, siege.Wave);
        Assert.True(siege.Score >= 5250);
        Assert.Equal(siege.Score, game.Settings.Record(relaxed));
        Assert.Equal(0, game.Settings.Record(!relaxed));
        Assert.True(game.Settings.Medals.HasFlag(Cheat.LittleGrunts));
        Assert.True(siege.Health > 0);
    }
}
