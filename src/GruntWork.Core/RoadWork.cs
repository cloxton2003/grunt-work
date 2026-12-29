using System.Numerics;

namespace GruntWork.Core;

public sealed partial class Siege
{
    public Expedition? Road { get; private set; }
    private readonly Dictionary<Seat, Vector2> departurePositions = [];

    public bool AtDeparture(Worker worker) => CanDepart && Road == null && worker.Count == 0 &&
        Pads.Any(p => p.Job == Job.Caravan && Vector2.Distance(worker.Position, p.At) <= 46);

    private bool TryDepart(Func<Seat, Command> command)
    {
        if (!Crew.Any(w => AtDeparture(w) && command(w.Seat).A)) return false;
        Road = new(Crew.Count, BaseNumber == 2);
        Throws.Clear();
        ReadOnlySpan<Vector2> formation =
        [
            new(-122, -208), new(-101, -99), new(105, -108),
            new(124, -197), new(170, 12), new(-175, 18)
        ];
        for (int i = 0; i < Crew.Count; i++)
        {
            var worker = Crew[i];
            departurePositions[worker.Seat] = worker.Position;
            worker.Position = Road.Cart + formation[i];
            worker.Motion = Vector2.Zero;
            worker.StowedThisStop = false;
            worker.Focus = null;
            worker.Repairing = null;
            worker.Progress = worker.Stroke = 0;
            worker.NoticeTicks = 0;
        }
        Events.Add(new(Sound.WaveStart, Road.Cart));
        return true;
    }

    private void Travel(Expedition road, Func<Seat, Command> command)
    {
        foreach (var worker in Crew)
        {
            var input = command(worker.Seat);
            if (worker.NoticeTicks > 0) worker.NoticeTicks--;
            if (worker.Sprint > 0) worker.Sprint--;
            if (worker.Stumble > 0)
            {
                worker.Stumble--;
                worker.Motion = Vector2.Zero;
                worker.Progress = worker.Stroke = 0;
                continue;
            }
            worker.Motion = input.Move;
            if (input.Move.X != 0) worker.Facing = Math.Sign(input.Move.X);
            var next = worker.Position + input.Move * worker.Speed;
            // Keep the crew on the canyon floor and clear of the field orders.
            float margin = road.RoadMargin;
            worker.Position = Vector2.Clamp(next, new(margin, road.Stop == RoadStop.Bridge ? 230 : 195), new(1280 - margin, 665));
            FieldTransfer(road, worker, input.A);
        }
        if (road.FallingRock is { Remaining: 1 } rock)
        {
            Events.Add(new(Sound.Impact, rock.Position));
            StunNearbyCrew(rock.Position);
        }
        road.Advance(Events);
        // Session resolves a successful campaign crossing into the next courtyard this tick.
        if (road.Integrity > 0 && (!road.Arrived || Campaign)) return;
        foreach (var worker in Crew)
        {
            worker.Position = departurePositions[worker.Seat];
            worker.Motion = Vector2.Zero;
            worker.Focus = null;
            worker.Progress = worker.Stroke = 0;
        }
        departurePositions.Clear();
        Road = null;
        Incident = road.Integrity == 0 ? "RETREAT! BACK TO BASE" : "ROAD CLEAR! DRILL COMPLETE";
        IncidentTicks = TickRate * 4;
        Events.Add(new(Sound.Horn, road.Cart));
    }

    // Reuse courtyard chopping poses and contact timing, but keep field goods out of the yard.
    private static readonly Pad FallenTree = new(Job.Gather, new(640, 243), Item.Log);
    private static readonly Pad ScrapWood = new(Job.Gather, new(452, 280), Item.Log);

    private void FieldTransfer(Expedition road, Worker worker, bool confirm)
    {
        bool moving = worker.Motion.Length() > .42f;
        if (moving) worker.StowedThisStop = false;
        if (worker.Count > 0 && confirm && road.AtWagon(worker.Position))
        {
            if (CaravanGoods.Contains(worker.Cargo) && CaravanStock(worker.Cargo) < CaravanCapacity(worker.Cargo))
            {
                caravan[worker.Cargo] = CaravanStock(worker.Cargo) + 1;
                if (--worker.Count == 0) worker.Cargo = Item.None;
            }
            else Return(worker);
            worker.Progress = 0;
            worker.StowedThisStop = true;
            worker.Say("STOWED");
            return;
        }

        if (!moving && WorkAlongRoad(road, worker)) return;
        if (worker.Focus != null) worker.Progress = 0;
        worker.Focus = null;
        worker.Stroke = 0;
        if (worker.Count > 0)
        {
            DeliverOnRoad(road, worker);
            worker.Progress = 0;
            return;
        }
        if (!moving && !worker.StowedThisStop)
        {
            foreach (var item in CaravanGoods)
            {
                if (CaravanStock(item) == 0 || !road.CanTake(item) ||
                    Vector2.Distance(worker.Position, road.Supply(item)) > 37) continue;
                worker.Progress += 1f / 12;
                if (worker.Progress < .999f) return;
                caravan[item]--;
                worker.Cargo = item;
                worker.Count = 1;
                Events.Add(new(Sound.Pickup, worker.Position));
                break;
            }
        }
        worker.Progress = 0;
    }

    private void DeliverOnRoad(Expedition road, Worker worker)
    {
        var item = worker.Cargo;
        if (item == Item.Log && road.Build(worker.Position))
            worker.Say(road.Planks == Expedition.BridgeCost ? "BRIDGE FIXED!" : "+1 PLANK");
        else if (item == Item.Kit && road.Integrity < 100 && Vector2.Distance(worker.Position, road.Cart) <= 34)
        {
            int repair = road.Repair(GateRepair + 15 * worker.Level(Perk.Patch));
            worker.Restored += repair;
            worker.Say($"+{repair} HP");
        }
        else if (!road.Escorts.Any(e => e.Supply(item, worker.Position))) return;

        if (item == Item.Kit) worker.KitsUsed++;
        Events.Add(new(item == Item.Arrows ? Sound.Unload : Sound.Hammer, worker.Position));
        if (--worker.Count == 0) worker.Cargo = Item.None;
        worker.Delivered++;
    }

    private bool WorkAlongRoad(Expedition road, Worker worker)
    {
        var position = worker.Position;
        if (road.Stop == RoadStop.Tree && Math.Abs(position.X - road.Tree.X) <= 185 &&
            Math.Abs(position.Y - FallenTree.At.Y) <= 55)
        {
            if (Chop(worker, FallenTree))
            {
                road.Clear(1 + worker.Level(Perk.Lumber));
                if (road.Stop == RoadStop.None)
                {
                    int loaded = PackFromRoad(Item.Log, Expedition.BridgeCost);
                    worker.Say(loaded == 0 ? "ROAD CLEAR!" : $"+{loaded} LOGS");
                    Events.Add(new(Sound.Break, road.Tree));
                }
            }
            return true;
        }
        if (worker.Count == 0 && NeedsSalvage(road) &&
            Vector2.Distance(position, road.Salvage) <= 55)
        {
            // There is always a way across, even after losing a carrier or using every log on shields.
            if (Chop(worker, ScrapWood))
            {
                worker.Cargo = Item.Log;
                worker.Count = 1;
                worker.Gathered++;
                worker.Say("SALVAGED");
            }
            return true;
        }
        if (road.CampInReach && Vector2.Distance(position, road.Camp) <= 61)
        {
            worker.Progress += 1f / Expedition.SearchTicks;
            if (worker.Progress < .999f) return true;
            int arrows = PackFromRoad(Item.Arrows, 3);
            int kits = PackFromRoad(Item.Kit, 1);
            if (arrows + kits > 0)
            {
                road.Search();
                worker.Say($"+{arrows} AMMO +{kits} KIT");
                Events.Add(new(Sound.Pickup, position));
            }
            else worker.Say("CART FULL");
            worker.Progress = 0;
            return true;
        }
        return false;
    }

    public bool NeedsSalvage(Expedition road) =>
        road.Stop == RoadStop.Bridge && CaravanStock(Item.Log) == 0 &&
        road.Planks + Crew.Where(w => w.Cargo == Item.Log).Sum(w => w.Count) < Expedition.BridgeCost;

    private int PackFromRoad(Item item, int amount)
    {
        int loaded = Math.Min(amount, CaravanCapacity(item) - CaravanStock(item));
        caravan[item] = CaravanStock(item) + loaded;
        return loaded;
    }

    private bool Chop(Worker worker, Pad tree)
    {
        if (worker.Focus != tree) worker.Progress = 0;
        worker.Focus = tree;
        float previous = worker.Progress;
        worker.Progress += 1f / 38;
        worker.Stroke = worker.Progress;
        if (previous < Worker.Contact && worker.Progress >= Worker.Contact)
            Events.Add(new(Sound.Chop, worker.Position) { OperatorSeat = worker.Seat.Number });
        if (worker.Progress < .999f) return false;
        worker.Progress = worker.Stroke = 0;
        return true;
    }
}
