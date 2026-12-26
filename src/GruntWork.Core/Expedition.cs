using System.Numerics;

namespace GruntWork.Core;

public sealed class Expedition
{
    public const int Interval = 5 * Siege.TickRate;
    public const int Duration = 8 * Interval;
    public int Elapsed { get; private set; }
    public int Integrity { get; private set; } = 100;
    public const int GateStrength = 10;
    public int EnemyGate { get; private set; } = GateStrength;
    public bool Assaulting { get; private set; }
    public bool Captured => Assaulting && EnemyGate == 0;
    public static Vector2 Ram => new(640, 260);
    private int assaultTicks;
    public int CounterattackIn => Interval - assaultTicks % Interval;

    internal void BeginAssault() => Assaulting = true;

    internal bool FeedRam(Item item, Vector2 position)
    {
        if (!Assaulting || Captured || item != Item.Log || Vector2.Distance(position, Ram) > 55) return false;
        EnemyGate = Math.Max(0, EnemyGate - 3);
        return true;
    }

    private void Assault(List<Effect> events)
    {
        assaultTicks++;
        if (assaultTicks % (2 * Siege.TickRate) == 0)
        {
            foreach (var escort in Escorts)
            {
                if (Captured || !escort.Fire()) continue;
                EnemyGate--;
                events.Add(new(Sound.Volley, escort.ArcherAt, new(640, 148)));
            }
        }
        if (!Captured && assaultTicks % Interval == 0)
        {
            Integrity = Math.Max(0, Integrity - 20);
            events.Add(new(Sound.Hit, Cart));
        }
    }

    public Escort[] Escorts { get; } = [new(-1), new(1)];
    internal static Vector2 Departure => new(640, 566);
    public Vector2 Cart => Departure - new Vector2(0, 60 * Elapsed / Duration);
    public Vector2 Supply(Item item) => Cart + new Vector2(item switch
    {
        Item.Log => -104, Item.Kit => 104, _ => 0
    }, 90);

    public bool CanTake(Item item) => item switch
    {
        Item.Arrows => true,
        Item.Log when Assaulting => true,
        Item.Log or Item.Kit => !Assaulting && Escorts.Any(e => e.NeedsRepair),
        _ => false
    };

    internal void Advance(List<Effect> events)
    {
        if (Assaulting)
        {
            Assault(events);
            return;
        }
        Elapsed++;
        foreach (var escort in Escorts)
        {
            bool impact = escort.Advance(Cart, Elapsed, events);
            if (impact) Integrity = Math.Max(0, Integrity - 20);
        }
    }
}

public enum RoadsideDefense { Absent, Broken, Ready, Spent }

public sealed class Escort(int side)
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
    public Vector2 Raider { get; private set; }
    public int Ammo { get; private set; } = 2;
    public int Barricade { get; private set; }
    public int RaiderLife { get; private set; }
    public bool Deployed { get; private set; }

    internal bool Fire()
    {
        if (Ammo == 0) return false;
        Ammo--;
        return true;
    }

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

    internal bool Advance(Vector2 cart, int tick, List<Effect> events)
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
        if (phase == 0) RaiderLife = 2;
        if (RaiderLife == 0) return false;
        Raider = Vector2.Lerp(new(Wall.X, 98), Wall, phase / (Expedition.Interval - 1f));
        if (phase >= 60 && phase % 45 == 0 && Fire())
        {
            RaiderLife--;
            events.Add(new(Sound.Volley, ArcherAt, Raider));
        }
        if (phase != Expedition.Interval - 1 || RaiderLife == 0) return false;
        RaiderLife = 0;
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
        Road = new();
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
            int margin = road.Assaulting ? 104 : 286;
            worker.Position = Vector2.Clamp(next, new(margin, 180), new(1280 - margin, 665));
            if (worker.Sprint > 0) worker.Sprint--;
            if (worker.NoticeTicks > 0) worker.NoticeTicks--;
            FieldTransfer(road, worker, input.A);
        }
        road.Advance(Events);
        if (road.Integrity > 0)
        {
            if (road.Elapsed < Expedition.Duration) return;
            if (Campaign)
            {
                if (!road.Assaulting)
                {
                    road.BeginAssault();
                    Events.Add(new(Sound.Horn, road.Cart));
                }
                return;
            }
        }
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
        if (worker.Count > 0)
        {
            if (confirm && Vector2.Distance(worker.Position, road.Cart) <= 50)
            {
                // Stow unwanted cargo without making the fortress reserve a field supply.
                if (CaravanGoods.Contains(worker.Cargo) && CaravanStock(worker.Cargo) < CaravanLimit)
                {
                    caravan[worker.Cargo] = CaravanStock(worker.Cargo) + 1;
                    if (--worker.Count == 0) worker.Cargo = Item.None;
                }
                else Return(worker);
                worker.Say("STOWED");
                return;
            }
            if (road.FeedRam(worker.Cargo, worker.Position))
            {
                Events.Add(new(Sound.Impact, Expedition.Ram));
                if (--worker.Count == 0) worker.Cargo = Item.None;
                worker.Delivered++;
                return;
            }
            if (road.Assaulting && worker.Cargo != Item.Arrows) return;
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
        if (worker.Motion.Length() > .42f)
        {
            worker.Progress = 0;
            return;
        }
        foreach (var item in CaravanGoods)
        {
            if (CaravanStock(item) == 0 || Vector2.Distance(worker.Position, road.Supply(item)) > 40 ||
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
