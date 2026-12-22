using GruntWork.Core;
using GruntWork.Game;
using Xunit.Abstractions;

namespace GruntWork.Tests;

public class PlayTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void CouchPlaythrough(bool full, bool relaxed)
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(full, relaxed);
        HashSet<Foe> bosses = [];
        int wave = 0;
        int votes = 0;
        for (int tick = 0; tick < 100000; tick++)
        {
            var last = game.Page;
            game.Tick(demo.Step(game));
            if (game.World is not Siege world) continue;
            if (game.Page == Page.Cards && last != Page.Cards)
            {
                foreach (var (seat, hand) in game.Hands)
                {
                    Assert.Equal(3, hand.Options.Distinct().Count());
                    foreach (var upgrade in hand.Options)
                    {
                        Assert.True(Catalog.Perks[upgrade].Wave <= world.Wave + 1);
                        Assert.True(world.Crew[seat].Skills[upgrade] < Catalog.Perks[upgrade].Cap);
                    }
                }
            }
            if (last != Page.Vote && game.Page == Page.Vote) votes++;
            foreach (var enemy in world.Enemies) if (enemy.Boss) bosses.Add(enemy.Type);
            if (world.Machines.Any(m => m.Stock.Any(n => n < 0 || n > world.Capacity)) || world.Crew.Any(w => w.Count < 0 || w.Count > w.Capacity) ||
                world.Reserve.Any(n => n < 0)) Assert.Fail("Invalid inventory");
            if (wave != world.Wave || game.Page == Page.Results)
            {
                wave = world.Wave;
                output.WriteLine($"Wave {wave} gate {world.Health}, clock {world.Clock}, deliveries {string.Join(',', world.Crew.Select(w => w.Delivered))}, cargo {string.Join(',', world.Crew.Select(w => w.Cargo))}, towers {world.Towers[0].Ammo} {world.Towers[1].Ammo}");
            }
            if (game.Page == Page.Results) break;
        }
        Assert.Equal(Page.Results, game.Page);
        Assert.Equal(relaxed, game.Relaxed);
        Assert.Equal(full ? 20 : 5, wave);
        Assert.True(game.World?.Health > 0);
        Assert.Equal(full ? 4 : 1, bosses.Count);
        Assert.Equal(full ? 6 : 1, votes);
        Assert.Equal(wave, game.Settings.Best);
        Assert.All(game.World.Crew, w => Assert.Equal(wave - 1, w.Picks));
    }
}
