using System.Numerics;

namespace GruntWork.Core;

public sealed class Expedition(int crewSize = 1)
{
    public const int Interval = 5 * Siege.TickRate;
    public const int Duration = 8 * Interval;
    public int Elapsed { get; private set; }
    public int Integrity { get; private set; } = 100;
    public Escort[] Escorts { get; } = [new(-1, crewSize), new(1, crewSize)];
    internal static Vector2 Departure => new(640, 566);
    public Vector2 Cart => Departure - new Vector2(0, 60 * Elapsed / Duration);

    public bool AtWagon(Vector2 position)
    {
        var offset = position - Cart;
        return Math.Abs(offset.X) <= 95 && offset.Y is >= -80 and <= 50;
    }

    // Cargo is mounted on the wagon: arrows at the tail, repairs on the rails.
    public Vector2 Supply(Item item) => Cart + (item switch
    {
        Item.Log => new Vector2(-58, -42),
        Item.Kit => new Vector2(58, -42),
        Item.Arrows => new Vector2(0, 12),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    });

    public bool CanTake(Item item) => item switch
    {
        Item.Arrows => true,
        Item.Log or Item.Kit => Escorts.Any(e => e.NeedsRepair),
        _ => false
    };

    internal void Advance(List<Effect> events)
    {
        Elapsed++;
        foreach (var escort in Escorts)
        {
            int breaches = escort.Advance(Cart, Elapsed, events);
            Integrity = Math.Max(0, Integrity - breaches * 10);
        }
    }
}

public enum RoadsideDefense { Absent, Broken, Ready, Spent }

public sealed class Raider(Foe type, int flank, int arrival)
{
    public Foe Type { get; } = type;
    public Vector2 Position { get; internal set; }
    internal int Flank { get; } = flank;
    internal int Arrival { get; } = arrival;
    internal int Life { get; set; } = type == Foe.Hound ? 1 : 2;
    internal int HitAt { get; set; } = -1;
}

public sealed class Escort(int side, int crewSize = 1)
{
    public const int WallStrength = 40;
    public int Side { get; } = side;
    private readonly Vector2 archerOffset = new(side * 274, -188);
    private Vector2 cartPosition = Expedition.Departure;
    public Vector2 ArcherAt => cartPosition + archerOffset;
    public Vector2 Wall => ArcherAt + new Vector2(0, -98);
    public Vector2 Carrier { get; private set; } = Expedition.Departure;
    public Vector2 RoadsideAt => Wall - new Vector2(Side * 146, 0);
    public RoadsideDefense Roadside { get; private set; }
    public bool NeedsRepair => Deployed && (Barricade < WallStrength || Roadside == RoadsideDefense.Broken);
    private readonly List<Raider> raiders = [];
    public IReadOnlyList<Raider> Raiders => raiders;
    public int Ammo { get; private set; } = crewSize <= 2 ? 3 : 5;
    public int Barricade { get; private set; }
    public bool Deployed { get; private set; }

    internal bool Supply(Item item, Vector2 position)
    {
        if (item == Item.Arrows && Ammo <= 2 && Vector2.Distance(position, ArcherAt) <= 54)
        {
            Ammo += 6;
            return true;
        }
        if (item is not (Item.Log or Item.Kit) || !NeedsRepair) return false;
        if (Roadside == RoadsideDefense.Broken && Vector2.Distance(position, RoadsideAt) <= 54)
        {
            Roadside = RoadsideDefense.Ready;
            return true;
        }
        if (Barricade < WallStrength && Vector2.Distance(position, Wall) <= 54)
        {
            Barricade = Math.Min(WallStrength, Barricade + (item == Item.Kit ? WallStrength : 20));
            return true;
        }
        return false;
    }

    internal int Advance(Vector2 cart, int tick, List<Effect> events)
    {
        cartPosition = cart;
        Carrier = Vector2.Lerp(cart, Wall, Math.Min(1, tick / (2f * Siege.TickRate)));
        if (!Deployed && tick >= 2 * Siege.TickRate)
        {
            Deployed = true;
            Barricade = WallStrength;
            events.Add(new(Sound.Hammer, Wall));
        }
        // Pass one ruined outwork per lane, ten seconds apart.
        if (tick == (Side < 0 ? 2 : 4) * Expedition.Interval)
            Roadside = RoadsideDefense.Broken;
        int phase = (tick - 1) % Expedition.Interval;
        if (phase == 0) SendPack((tick - 1) / Expedition.Interval);
        return FightPack(phase, cart, events);
    }

    private void SendPack(int wave)
    {
        int flank = wave % 2 == 0 ? Side : -Side;
        // Stagger contact so a late delivery can still stop the back of the pack.
        const int last = Expedition.Interval - 1;
        raiders.Add(new(Foe.Knight, 0, last - 60));
        raiders.Add(new(Foe.Hound, flank, last - 40));
        if (crewSize >= 3) raiders.Add(new(Foe.Shield, -flank, last - 20));
        if (crewSize >= 4 && wave >= 4 && flank > 0) raiders.Add(new(Foe.Hound, -2 * Side, last));
    }

    private int FightPack(int phase, Vector2 cart, List<Effect> events)
    {
        int breaches = 0;
        for (int i = raiders.Count - 1; i >= 0; i--)
        {
            var raider = raiders[i];
            if (phase == raider.HitAt) raider.Life--;
            if (raider.Life == 0 || phase == raider.Arrival)
            {
                if (raider.Life > 0 && Strike(cart, events)) breaches++;
                raiders.RemoveAt(i);
                continue;
            }
            int offset = raider.Flank * 54;
            var start = new Vector2(Wall.X + offset, 99 - 23 * Math.Abs(raider.Flank));
            var target = Wall + new Vector2(offset * .8f, -35);
            raider.Position = Vector2.Lerp(start, target, (float)phase / raider.Arrival);
        }
        if (Ammo > 0 && phase >= Siege.TickRate && (phase - Siege.TickRate) % 36 == 0)
        {
            int impact = phase + Siege.ArrowFlight;
            var target = raiders.Find(raider => raider.Arrival >= impact);
            if (target == null) return breaches;
            Ammo--;
            events.Add(new(Sound.Volley, ArcherAt, target.Position - new Vector2(0, 22)));
            target.HitAt = impact;
        }
        return breaches;
    }

    private bool Strike(Vector2 cart, List<Effect> events)
    {
        if (Roadside == RoadsideDefense.Ready)
        {
            Roadside = RoadsideDefense.Spent;
            events.Add(new(Sound.Hit, RoadsideAt));
            return false;
        }
        bool breached = Barricade == 0;
        if (!breached) Barricade -= 20;
        events.Add(new(Sound.Hit, breached ? cart : Wall));
        return breached;
    }
}

public sealed partial class Siege
{
    public Expedition? Road { get; private set; }
    private readonly Dictionary<Seat, Vector2> departurePositions = [];

    public bool AtDeparture(Worker worker) => CanDepart && Road == null && worker.Count == 0 &&
        Pads.Any(p => p.Job == Job.Caravan && Vector2.Distance(worker.Position, p.At) <= 46);

    private bool TryDepart(Func<Seat, Command> command)
    {
        if (!Crew.Any(w => AtDeparture(w) && command(w.Seat).A)) return false;
        Road = new(Crew.Count);
        Throws.Clear();
        ReadOnlySpan<Vector2> formation =
        [
            new(0, -186), new(-105, -132), new(105, -132),
            new(-174, -40), new(174, -40), new(0, -286)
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
            worker.Motion = input.Move;
            if (input.Move.X != 0) worker.Facing = Math.Sign(input.Move.X);
            var next = worker.Position + input.Move * worker.Speed;
            // Keep the crew on the canyon floor and clear of the field orders.
            const int margin = 286;
            worker.Position = Vector2.Clamp(next, new(margin, 180), new(1280 - margin, 665));
            if (worker.Sprint > 0) worker.Sprint--;
            if (worker.NoticeTicks > 0) worker.NoticeTicks--;
            FieldTransfer(road, worker, input.A);
        }
        road.Advance(Events);
        // Session resolves a successful campaign crossing into the next courtyard this tick.
        if (road.Integrity > 0 && (road.Elapsed < Expedition.Duration || Campaign)) return;
        foreach (var worker in Crew)
        {
            worker.Position = departurePositions[worker.Seat];
            worker.Motion = Vector2.Zero;
            worker.Progress = 0;
        }
        departurePositions.Clear();
        Road = null;
        Incident = road.Integrity == 0 ? "RETREAT! BACK TO BASE" : "ROAD CLEAR! DRILL COMPLETE";
        IncidentTicks = TickRate * 4;
        Events.Add(new(Sound.Horn, road.Cart));
    }

    private void FieldTransfer(Expedition road, Worker worker, bool confirm)
    {
        bool moving = worker.Motion.Length() > .42f;
        if (moving) worker.StowedThisStop = false;
        if (worker.Count > 0)
        {
            if (confirm && road.AtWagon(worker.Position))
            {
                // Stow unwanted cargo without making the fortress reserve a field supply.
                if (CaravanGoods.Contains(worker.Cargo) && CaravanStock(worker.Cargo) < CaravanCapacity(worker.Cargo))
                {
                    caravan[worker.Cargo] = CaravanStock(worker.Cargo) + 1;
                    if (--worker.Count == 0) worker.Cargo = Item.None;
                }
                else Return(worker);
                // Stowing now shares the same spot as pickup. Don't undo it while idle.
                worker.StowedThisStop = true;
                worker.Say("STOWED");
                return;
            }
            foreach (var escort in road.Escorts)
            {
                var previous = escort.Roadside;
                if (!escort.Supply(worker.Cargo, worker.Position)) continue;
                if (previous != escort.Roadside) worker.Say("+1 BLOCK");
                Events.Add(new(worker.Cargo == Item.Arrows ? Sound.Unload : Sound.Hammer, worker.Position));
                if (--worker.Count == 0) worker.Cargo = Item.None;
                worker.Delivered++;
                return;
            }
            return;
        }
        if (moving || worker.StowedThisStop)
        {
            worker.Progress = 0;
            return;
        }
        foreach (var item in CaravanGoods)
        {
            if (CaravanStock(item) == 0 || Vector2.Distance(worker.Position, road.Supply(item)) > 37 ||
                !road.CanTake(item)) continue;
            worker.Progress += 1f / 12;
            if (worker.Progress < 1) return;
            caravan[item]--;
            worker.Cargo = item;
            worker.Count = 1;
            Events.Add(new(Sound.Pickup, worker.Position));
            break;
        }
        worker.Progress = 0;
    }
}
