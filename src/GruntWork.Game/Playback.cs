using GruntWork.Core;
using System.Numerics;

namespace GruntWork.Game;

// Reproducible couch playthrough for frame inspection. Only sends ordinary inputs.
internal sealed class Playback(bool full = false, bool relaxed = false, bool campaign = false, int seats = 5)
{
    private int frame;
    private Page last;
    private bool checkedPause;
    private bool inspectedCheats;
    private readonly int[] routes = new int[6];
    private Vector2[][]? routesBySeat;
    private Siege? routeSite;

    private static Vector2[][] Stops(Siege world)
    {
        Vector2 At(Job job, Item item) => world.Pads.First(p => p.Job == job && p.Item == item).At;
        var input = At(Job.Input, Item.Log);
        var arrows = At(Job.Output, Item.Arrows);
        int near = arrows.X > 640 ? 1 : -1;
        // Cross inside the near tower's drop radius only on its own supply route.
        var crossing = new Vector2(world.Map == Keep.Bogkeep ? 800 : arrows.X, 308);
        return [
            [At(Job.Gather, Item.Log), input],
            [At(Job.Gather, Item.Ore), At(Job.Input, Item.Ore)],
            [At(Job.Output, Item.Iron), new(input.X,510), input, new(input.X,510)],
            [arrows, crossing, Archer.Dock(-near), crossing],
            [arrows, Archer.Dock(near)]
        ];
    }

    // Detour from the supply route using ordinary movement and stop-to-use inputs.
    internal static Vector2? FightFire(Siege yard, Worker worker)
    {
        var fire = yard.Towers.FirstOrDefault(t => t.Building.Burning)?.Building;
        if (fire == null) return null;

        var delta = (worker.HasWater ? fire.Position : yard.Well) - worker.Position;
        float reach = worker.HasWater ? 55 : Siege.WellRadius + 12;
        return delta.Length() <= reach ? Vector2.Zero : Vector2.Normalize(delta);
    }

    // Let the miner handle repairs so both arrow couriers can keep running.
    private static Vector2? MakeRepairs(Siege yard, Worker worker)
    {
        var target = yard.Machines.FirstOrDefault(m => m.Building.NeedsKit);
        if (target == null && (!yard.GateNeedsKit || yard.MaxHealth - yard.Health < Siege.GateRepair)) return null;
        if (worker.Cargo is Item.None or Item.Ore && yard.Machines[0].Stock[(int)Item.Ore] < 2) return null;
        Vector2 Walk(Vector2 destination, int reach = 18)
        {
            var delta = destination - worker.Position;
            return delta.Length() <= reach ? Vector2.Zero : Vector2.Normalize(delta);
        }

        if (worker.Cargo == Item.Kit)
        {
            if (target != null) return Walk(target.Building.Position, 78);
            return Walk(yard.Pads.Single(p => p.Job == Job.Gate).At, 43);
        }
        var output = yard.Pads.Single(p => p.Job == Job.Output && p.Item == Item.Kit);
        var bench = yard.Machines.Single(m => m.Recipe.Product == Item.Kit);
        if (yard.Available(output) > 0 || bench.Ready) return Walk(output.At);

        var ingredient = bench.Stock[(int)Item.Log] == 0 ? Item.Log : Item.Iron;
        if (worker.Cargo != ingredient)
        {
            var source = yard.Pads.Single(p => p.Item == ingredient && p.Job is Job.Gather or Job.Output);
            return Walk(source.At);
        }
        var input = yard.Pads.Single(p => p.Job == Job.Input && p.Machine == bench);
        // Cross below the other workshops to avoid dropping the ingredients there.
        if (Math.Abs(worker.Position.X - input.At.X) > 35) return Walk(new(input.At.X, 538));
        return Walk(input.At);
    }

    private static Reading CampaignInput(Siege site, string id, int seat)
    {
        var worker = site.Crew[seat];
        Reading Walk(Vector2 target)
        {
            var delta = target - worker.Position;
            return new(id, id, delta.Length() < 10 ? default : Vector2.Normalize(delta));
        }

        var logs = site.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Log).At;
        var cart = site.Pads.Single(p => p.Job == Job.Caravan).At;
        if (site.Road is { } road)
        {
            if (worker.Count > 0 && !Siege.CaravanGoods.Contains(worker.Cargo))
                return road.AtWagon(worker.Position) ? new(id, id, default, true) : Walk(road.Cart);
            if (seat == 2)
            {
                if (road.Stop == RoadStop.Tree) return Walk(road.Tree + new Vector2(78, 55));
                if (road.Integrity < 100)
                {
                    if (worker.Cargo == Item.Kit) return Walk(road.Cart);
                    if (worker.Count == 0 && site.CaravanStock(Item.Kit) > 0) return Walk(road.Supply(Item.Kit));
                }
                return road.Stop == RoadStop.Bridge ? new(id, id, default) : Walk(road.Cart + new Vector2(214, -12));
            }
            bool builder = site.Crew.Count == 1 || seat == 1;
            if (builder && road.Stop == RoadStop.Tree) return Walk(road.Tree + new Vector2(-70, 52));
            if (builder && road.Stop == RoadStop.Bridge)
            {
                if (worker.Cargo == Item.Log) return Walk(road.Bridge);
                if (worker.Count == 0)
                    return Walk(site.CaravanStock(Item.Log) == 0 ? road.Salvage : road.Supply(Item.Log));
            }
            else if (seat == 1 && road.CampInReach)
            {
                // Meet the passing tent a little ahead of it, then stop to search.
                var offset = worker.Position - road.Camp;
                if (worker.Progress > 0 || offset.Y >= 0 && offset.Length() < 55)
                    return new(id, id, default);
                return Walk(road.Camp + new Vector2(road.SecondLeg ? -28 : 28, 42));
            }
            else if (seat == 1) return Walk(road.Cart + new Vector2(-135, 12));

            if (worker.Count > 0 && (worker.Cargo != Item.Arrows || builder && road.Stop == RoadStop.Bridge))
                return road.AtWagon(worker.Position)
                    ? new(id, id, default, road.Elapsed % 2 == 0) : Walk(road.Cart);
            var archer = road.Escorts[seat == 0 ? 0 : 1];
            if (site.Crew.Count == 1 && road.Escorts[1].Ammo < archer.Ammo)
                archer = road.Escorts[1];
            if (worker.Count > 0)
            {
                // Wait just inside the lane until the archer can accept another bundle.
                float offset = archer.Ammo <= 2 ? 43 : 95;
                return Walk(archer.ArcherAt - new Vector2(archer.Side * offset, 0));
            }
            return Walk(road.Supply(Item.Arrows));
        }

        if (site.Rebuilding)
        {
            // Cross above the benches so they don't take lumber intended for the gate.
            if (worker.Count == 0 || (worker.Count < 2 && worker.Position.Y > 500))
                return Walk(logs);
            if (worker.Position.Y > 280) return Walk(new(logs.X, 260));
            return Walk(site.Pads.Single(p => p.Job == Job.Gate).At);
        }
        if (seat is 3 or 4)
        {
            var output = site.Pads.Single(p => p.Job == Job.Output && p.Item == Item.Arrows);
            return Walk(worker.Count > 0 ? cart : output.At);
        }
        if (worker.Cargo == Item.Log && site.CaravanStock(Item.Log) == Siege.CaravanLimit &&
            site.Pads.FirstOrDefault(p => p.Job == Job.Input && site.Accepts(p, Item.Log)) is Pad input)
            return Walk(input.At);
        if (worker.Count > 0) return Walk(cart);
        if (site.CaravanStock(Item.Log) < Siege.RebuildLogs + Expedition.BridgeCost) return Walk(logs);
        if (site.CaravanStock(Item.Arrows) < 14) return Walk(cart);
        return site.AtDeparture(worker) ? new(id, id, default, true) : Walk(cart);
    }

    public Reading[] Step(Session session)
    {
        if (last != session.Page) { last = session.Page; frame = 0; }
        frame++;
        return Enumerable.Range(0, seats).Select(i => Input(session, i)).ToArray();
    }
    private Reading Input(Session session, int i)
    {
        string id = "Demo" + i;
        if (session.Preview && !inspectedCheats)
        {
            if (session.Page == Page.Title)
                return new(id, id, i == 0 && frame is 2 or 4 or 6 ? Vector2.UnitY : default, i == 0 && frame == 8);
            if (session.Page == Page.Achievements && i == 0)
            {
                inspectedCheats = frame == 25;
                return new(id, id, frame is 4 or 6 or 10 or 14 or 18 ? Vector2.UnitY : default,
                    A: frame is 2 or 8 or 12 or 16 or 20, B: inspectedCheats);
            }
        }
        if (campaign && session.Page == Page.Title)
            return new(id, id, i == 0 && frame is 2 or 4 ? Vector2.UnitY : default, i == 0 && frame == 6);
        if (campaign && session.Page == Page.Yard && session.World is Siege site)
        {
            if (frame < 3) return new(id, id, default);
            if (site.Rebuilding || site.Road != null)
            {
                routesBySeat = null;
                return i == 0 || site.Road != null && i is 1 or 2 or 3
                    ? CampaignInput(site, id, i) : new(id, id, default);
            }
            if (site.Packing && (i is 0 or 3 || i == 4 && site.Crew[i].Cargo == Item.Arrows))
                return CampaignInput(site, id, i);
        }
        if (session.Page == Page.Title) return new(id, id, full && i == 0 && frame == 2 ? Vector2.UnitY : default, i == 0 && frame == 4);
        // Leave a draw between joining and advancing, even after a slow screenshot readback.
        if (session.Page == Page.Tavern) return new(id, id, default, frame == 4 || i == 0 && frame == 14);
        if (session.Page == Page.Lobby)
        {
            bool captain = i == 0;
            var move = relaxed && captain ? frame switch
            {
                8 => Vector2.UnitY,
                10 => Vector2.UnitX,
                _ => default
            } : Vector2.Zero;
            // Preview different portraits, then restore the baseline crew for the siege.
            if (!relaxed && i > 0)
            {
                int steps = Math.Min(i, 3);
                if (frame % 2 == 0 && frame >= 6 && frame < 6 + steps * 2) move = Vector2.UnitX;
                if (frame % 2 == 0 && frame >= 14 && frame < 14 + steps * 2) move = -Vector2.UnitX;
            }
            return new(id, id, move, captain && frame is 12 or 23,
                Start: frame == 21, Customize: captain && !relaxed && frame == 10,
                Setup: captain && relaxed && frame == 6);
        }
        if (session.Page == Page.Pause) return new(id, id, default, Start: i == 0 && frame == 12);
        if (!checkedPause && session.Page == Page.Yard && session.World?.Clock >= 400 && i == 0)
        {
            checkedPause = true;
            return new(id, id, default, Start: true);
        }
        if (session.Page == Page.Cards && session.Hands.TryGetValue(i, out var hand))
        {
            // Choose for the job being demonstrated, rather than taking every highlighted mastery.
            Perk[] priorities = seats == 1 || i >= 3
                ? [Perk.Heads, Perk.Busy, Perk.Stitch, Perk.Boots, Perk.Sprint, Perk.Back, Perk.Light, Perk.Stocked, Perk.Reach]
                : [Perk.Busy, Perk.Stitch, Perk.Bellows, Perk.Boots, Perk.Sprint, Perk.Light, Perk.Stocked, Perk.Back];
            int slot = priorities.Select(id => Array.IndexOf(hand.Options, (int)id)).FirstOrDefault(index => index >= 0);
            return new(id, id, frame % 24 == 8 && slot > 0 ? (slot == 1 ? Vector2.UnitX : -Vector2.UnitX) : default, frame % 24 == 0);
        }
        if (session.Page != Page.Yard || session.World == null || frame < 3) return new(id, id, default);
        var worker = session.World.Crew[i];
        if (routesBySeat == null || routeSite != session.World)
        {
            routeSite = session.World;
            Array.Clear(routes);
            routesBySeat = Stops(session.World);
        }
        if (i == 0 && !session.World.Packing && FightFire(session.World, worker) is Vector2 rescue)
            return new(id, id, rescue);
        if (i == 1 && !session.World.Packing && session.World.Active(session.World.Catapult) &&
            session.World.Stones < 2 && session.World.Machines[0].Stock[(int)Item.Ore] >= 2 &&
            worker.Cargo == Item.Ore && worker.Count >= 2)
        {
            routes[i] = 0;
            return new(id, id, Vector2.Normalize(session.World.Catapult.At - worker.Position));
        }
        if (i == 1 && !session.World.Packing && MakeRepairs(session.World, worker) is Vector2 repair)
        {
            routes[i] = 0;
            return new(id, id, repair);
        }
        int role = session.World.Packing && i == 4 ? 0 : i;
        var stops = routesBySeat[role];
        int index = routes[i] % stops.Length;
        // Hot Pocket can turn ore into iron while the miner waits at a full bin.
        bool smelted = role == 1 && worker.Cargo == Item.Iron;
        if (role is 0 or 1 && index == 1 && (worker.Count == 0 || smelted))
        {
            routes[i]++;
            index = 0;
        }
        // When both couriers are waiting for the same batch, feed the emptier tower first.
        if (role >= 3 && index == 0 && worker.Count == 0 && !session.World.Packing)
        {
            int side = stops[role == 3 ? 2 : 1].X < 640 ? -1 : 1;
            if (session.World.Tower(side).Ammo > session.World.Tower(-side).Ammo + 6)
            {
                var wait = stops[0] + new Vector2(0, 60) - worker.Position;
                return new(id, id, wait.Length() < 9 ? default : Vector2.Normalize(wait));
            }
        }
        // Avoid unloading the fletcher's logs at the central kit bench.
        if (role == 0 && index == 1 && session.World.Map == Keep.Bogkeep && worker.Position.X < 850)
            return new(id, id, Vector2.Normalize(new Vector2(880, 510) - worker.Position));
        var delta = stops[index] - worker.Position;
        if (delta.Length() < 9)
        {
            Item cargo = role switch { 0 => Item.Log, 1 => Item.Ore, 2 => Item.Iron, _ => Item.Arrows };
            bool loaded = worker.Cargo == cargo && (worker.Count >= 2 || role >= 3);
            if (index == 0 ? loaded : worker.Count == 0 || stops[index].Y == 510 || stops[index].Y == 308)
                routes[i] = (index + 1) % stops.Length;
            return new(id, id, default);
        }
        return new(id, id, Vector2.Normalize(delta));
    }
}
