using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class CampaignTests
{
    [Fact]
    public void FailedAssaultReturnsToLaunchSiteWithUnspentStock()
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(campaign: true);
        for (int tick = 0; tick < 5000 && game.World?.Road?.Assaulting != true; tick++)
            game.Tick(demo.Step(game));
        var home = Assert.IsType<Siege>(game.World);
        var road = Assert.IsType<Expedition>(home.Road);
        Assert.True(road.Assaulting);
        var idle = demo.Step(game).Select(r => new Reading(r.Id, r.Name, default)).ToArray();
        int integrity = road.Integrity;
        for (int i = 0; i < Expedition.Interval; i++) game.Tick(idle);
        Assert.Equal(integrity - 20, road.Integrity);
        for (int i = 0; i < 5 * Expedition.Interval && home.Road != null; i++) game.Tick(idle);
        Assert.Same(home, game.World);
        Assert.Null(home.Road);
        Assert.Equal(4, home.CaravanStock(Item.Log));
        Assert.Equal(Page.Yard, game.Page);
        Assert.Contains("RETREAT", home.Incident);
    }

    [Fact]
    public void CaptureDepartRetreatLoseRecaptureAndDefendHome()
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(campaign: true);
        void Step() => game.Tick(demo.Step(game));
        void Until(Func<bool> done)
        {
            for (int i = 0; i < 7000 && !done(); i++) Step();
            var site = game.World;
            Assert.True(done(), $"{game.Page} {site?.Map} {site?.Health} {site?.Crew[0].Position} " +
                $"{site?.Crew[0].Cargo} logs {site?.CaravanStock(Item.Log)} arrows {site?.CaravanStock(Item.Arrows)} " +
                $"road {site?.Road?.Elapsed} {site?.Incident}");
        }
        Until(() => game.World?.Road != null);
        var home = Assert.IsType<Siege>(game.World);
        var leader = home.Crew[0];
        int homeClock = home.Clock;
        Until(() => home.Road?.Assaulting == true);
        Until(() => game.World?.Rebuilding == true);
        var forward = Assert.IsType<Siege>(game.World);
        Assert.Equal(Keep.Frostfang, forward.Map);
        Assert.Same(leader, forward.Crew[0]);
        Assert.False(forward.AtDeparture(leader));
        Until(() => !forward.Rebuilding);
        Assert.Equal(Siege.RebuildTarget, forward.Health);
        Assert.Equal(homeClock, home.Clock);
        Assert.Equal(2, forward.BaseNumber);
        leader.Position = forward.Pads.Single(p => p.Job == Job.Caravan).At;
        var input = demo.Step(game);
        input[0] = input[0] with { A = true };
        game.Tick(input);
        Assert.NotNull(forward.Road);
        Until(() => forward.Road == null);
        Assert.Same(forward, game.World);
        Assert.Contains("RETREAT", forward.Incident);
        Until(() => game.World == home);
        Assert.Same(home, game.World);
        Assert.Equal(Page.Yard, game.Page);
        Assert.Equal(homeClock, home.Clock);
        Assert.Same(leader, home.Crew[0]);
        Until(() => game.World is { BaseNumber: 2, Rebuilding: false });
        Assert.NotSame(forward, game.World);
        Until(() => game.World == home);
        Assert.Same(home, game.World);
        var idle = demo.Step(game).Select(r => new Reading(r.Id, r.Name, default)).ToArray();
        for (int i = 0; i < 7000 && game.Page == Page.Yard; i++) game.Tick(idle);
        Assert.Equal(Page.Results, game.Page);
    }
}
