using GruntWork.Core;
using GruntWork.Game;
using System.Numerics;

namespace GruntWork.Tests;

public class CampaignTests(Xunit.Abstractions.ITestOutputHelper output)
{
    // One runner alternates tower loads with a complete lumber/ore/iron circuit.
    private sealed class SoloRoute
    {
        private Siege? site;
        private int stop, wait, wave;
        private bool packing;
        private (Vector2 Position, int Take)[] route = [];

        public Reading Command(Siege yard, Reading idle)
        {
            var worker = yard.Crew[0];
            if (site != yard || wave != yard.Wave || packing != yard.Packing)
            {
                if (site != yard || packing != yard.Packing)
                {
                    stop = wait = 0;
                    route = Route(yard);
                }
                site = yard;
                wave = yard.Wave;
                packing = yard.Packing;
                return new(idle.Id, idle.Name, default);
            }
            if (!packing && Playback.FightFire(yard, worker) is Vector2 rescue)
                return new(idle.Id, idle.Name, rescue);
            var (target, take) = route[stop];
            if (packing && yard.CaravanStock(Item.Arrows) >= 3 && yard.CaravanStock(Item.Log) >= 4 && worker.Count == 0)
            {
                target = yard.Pads.Single(p => p.Job == Job.Caravan).At;
                if (yard.AtDeparture(worker)) return new(idle.Id, idle.Name, default, true);
            }
            var delta = target - worker.Position;
            if (delta.Length() > 11) return new(idle.Id, idle.Name, Vector2.Normalize(delta));
            // A full stack left over from the last stop may need a cargo swap.
            bool collected = take > 0 && worker.Count >= take &&
                yard.Pads.Any(p => p.At == target && p.Item == worker.Cargo);
            if (worker.Repairing == null && (take < 0 || take == 0 && worker.Count == 0 || collected || ++wait > 115))
            {
                stop = (stop + 1) % route.Length;
                wait = 0;
            }
            return new(idle.Id, idle.Name, default);
        }

        private static (Vector2, int)[] Route(Siege yard)
        {
            Vector2 At(Job job, Item item) => yard.Pads.First(p => p.Job == job && p.Item == item).At;
            var arrows = At(Job.Output, Item.Arrows);
            var rack = At(Job.Input, Item.Log);
            var ore = At(Job.Gather, Item.Ore);
            var iron = At(Job.Output, Item.Iron);
            var logs = At(Job.Gather, Item.Log);
            int side = arrows.X > 640 ? 1 : -1;
            var high = new Vector2(arrows.X, 307);
            var cart = new Vector2(640, 600);
            (Vector2, int)[] deliveries = yard.Packing
                ? [(logs,2), (cart,0), (arrows,2), (cart,0)]
                : [(arrows,2), (Archer.Dock(side),0), (arrows,2), (high,-1), (Archer.Dock(-side),0)];
            return [
                .. deliveries,
                (logs,2), (new(rack.X,490),-1), (rack,0),
                (new(rack.X,490),-1), (new(ore.X,490),-1), (ore,2), (At(Job.Input,Item.Ore),0),
                (new(ore.X,650),-1), (new(iron.X,650),-1), (iron,2), (new(iron.X,490),-1), (new(rack.X,490),-1),
                (rack,0), (new(rack.X,480),-1), (new(arrows.X,480),-1)
            ];
        }
    }

    [Fact]
    public void ThirdFortressShowsTheBreachBeforeTheWholeCrewFallsBack()
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(campaign: true, seats: 5);
        Siege? second = null;
        for (int tick = 0; tick < 60000; tick++)
        {
            game.Tick(demo.Step(game));
            if (game.World is { BaseNumber: 2 } site) second = site;
            if (game.World is { FinalBase: true, Rebuilding: false }) break;
        }
        var third = Assert.IsType<Siege>(game.World);
        Assert.True(third.FinalBase);
        Assert.NotNull(second);
        var workers = third.Crew.ToArray();
        var idle = demo.Step(game).Select(r => new Reading(r.Id, r.Name, default)).ToArray();
        for (int tick = 0; tick < 700 && third.Clock < 0; tick++) game.Tick(idle);
        Assert.Equal(0, third.Clock);
        var attacker = new Enemy(Foe.Knight, 120, 3, 0, 5) { Distance = 1 };
        attacker.Attack = attacker.Windup - 2;
        third.Enemies.Add(attacker);
        third.Health = 1;
        game.Tick(idle);
        Assert.Same(third, game.World);
        Assert.Null(third.RetreatDestination);
        for (int tick = 0; tick < Siege.RetreatDuration; tick++)
        {
            game.Tick(idle);
            Assert.Equal(0, third.Health);
            Assert.Equal(2, third.Clock);
            Assert.Same(third, game.World);
            Assert.Equal(second.Map, third.RetreatDestination);
            Assert.Equal(Page.Yard, game.Page);
        }
        game.Tick(idle);
        Assert.Same(second, game.World);
        Assert.Equal(workers, second.Crew);
        Assert.Empty(third.Crew);
        Assert.False(second.Packing);
    }

    [Fact]
    public void LosingTerritoryReplaysDefenseWithoutDuplicateRewards()
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(campaign: true);
        void PlayUntil(Func<bool> done)
        {
            for (int i = 0; i < 30000 && !done() && game.Page != Page.Results; i++)
                game.Tick(demo.Step(game));
            Assert.True(done(), $"{game.Page}: {game.World?.Map} wave {game.World?.Wave}");
        }
        PlayUntil(() => game.World is { Packing: true });
        var home = Assert.IsType<Siege>(game.World);
        var leader = home.Crew[0];
        Assert.Equal(5, home.Wave);
        PlayUntil(() => game.World is { BaseNumber: 2, Rebuilding: false });
        var forward = Assert.IsType<Siege>(game.World);
        var idle = demo.Step(game).Select(r => new Reading(r.Id, r.Name, default)).ToArray();
        void AbandonDefense(Siege site)
        {
            for (int i = 0; i < 5000 && game.World == site && game.Page == Page.Yard; i++) game.Tick(idle);
            Assert.Equal(0, site.Health);
        }
        AbandonDefense(forward);
        Assert.Same(home, game.World);
        Assert.Same(leader, home.Crew[0]);
        Assert.False(home.CanDepart);
        var upgrades = home.Improvements.ToArray();
        PlayUntil(() => home.Packing);
        Assert.Equal(5, leader.Picks);
        Assert.Equal(upgrades, home.Improvements);
        PlayUntil(() => game.World is { BaseNumber: 2, Rebuilding: false });
        Assert.NotSame(forward, game.World);
        AbandonDefense(Assert.IsType<Siege>(game.World));
        AbandonDefense(home);
        Assert.Equal(Page.Results, game.Page);
    }

    [Fact]
    public void FailedAssaultReturnsToLaunchSiteWithUnspentStock()
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(campaign: true);
        for (int tick = 0; tick < 28000 && game.World?.Road?.Assaulting != true; tick++)
            game.Tick(demo.Step(game));
        var home = Assert.IsType<Siege>(game.World);
        var road = Assert.IsType<Expedition>(home.Road);
        Assert.True(road.Assaulting);
        Assert.True(road.CanTake(Item.Log));
        Assert.False(road.CanTake(Item.Kit));
        var idle = demo.Step(game).Select(r => new Reading(r.Id, r.Name, default)).ToArray();
        int integrity = road.Integrity;
        int logs = home.CaravanStock(Item.Log);
        for (int i = 0; i < Expedition.Interval; i++) game.Tick(idle);
        Assert.Equal(integrity - 20, road.Integrity);
        for (int i = 0; i < 5 * Expedition.Interval && home.Road != null; i++) game.Tick(idle);
        Assert.Same(home, game.World);
        Assert.Null(home.Road);
        Assert.Equal(logs, home.CaravanStock(Item.Log));
        Assert.Equal(Page.Yard, game.Page);
        Assert.Contains("RETREAT", home.Incident);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(1)]
    public void CompleteCampaign(int seats)
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(campaign: true, seats: seats);
        var solo = new SoloRoute();
        HashSet<int> waves = [];
        HashSet<Keep> sites = [];
        bool king = false;
        string trace = "";
        Siege? previous = null;
        double seconds = 0;
        for (int tick = 0; tick < 100000 && game.Page != Page.Results; tick++)
        {
            seconds += 1d / (game.Page == Page.Yard ? Siege.TickRate : 60);
            var readings = demo.Step(game);
            if (seats == 1 && game.Page == Page.Yard && game.World is { Road: null, Rebuilding: false } yard)
                readings[0] = solo.Command(yard, readings[0]);
            game.Tick(readings);
            if (game.World is not Siege site) continue;
            if (previous != site || !waves.Contains(site.Wave))
            {
                trace += $" {site.Map}:{site.Wave}/{site.Health}/{site.Crew[0].Volleys}";
                previous = site;
            }
            waves.Add(site.Wave);
            if (!site.Rebuilding) sites.Add(site.Map);
            king |= site.Enemies.Any(e => e.Type == Foe.King);
        }
        var end = Assert.IsType<Siege>(game.World);
        output.WriteLine($"{seats} seats: {seconds / 60:F2} simulated minutes. {trace}");
        Assert.True(game.Page == Page.Results && end.Health > 0,
            $"{game.Page} {end.Map} wave {end.Wave} hp {end.Health} clock {end.Clock} packing {end.Packing} rebuild {end.Rebuilding} road {end.Road?.Elapsed} cart {end.CaravanStock(Item.Log)}/{end.CaravanStock(Item.Arrows)} " +
            string.Join(" ", end.Crew.Select(w => $"{w.Position}:{w.Cargo}{w.Count}")) + trace);
        Assert.Equal(20, waves.Count);
        Assert.Equal(3, sites.Count);
        Assert.True(king);
        Assert.True(end.FinalBase);
        Assert.False(end.CanDepart);
        Assert.DoesNotContain(end.Pads, p => p.Job == Job.Caravan && end.Active(p));
        foreach (var item in Siege.CaravanGoods) Assert.Equal(0, end.CaravanStock(item));
        Assert.Equal(20, game.Settings.Best);
        Assert.True(game.Settings.Medals.HasFlag(Cheat.InvincibleGate));
        Assert.Equal(0, game.Settings.EndlessBest);
        Assert.All(end.Crew, worker => Assert.Equal(19, worker.Picks));
    }
}
