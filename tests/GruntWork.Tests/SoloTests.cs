using GruntWork.Core;
using GruntWork.Game;
using System.Numerics;
using Xunit.Abstractions;

namespace GruntWork.Tests;

public class SoloTests(ITestOutputHelper output)
{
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
            if (game.Page is Page.Vote or Page.Cards) { Send(); Tap(); continue; }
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
