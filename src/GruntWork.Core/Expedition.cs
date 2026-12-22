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
    public Vector2 Cart => new(640, 548 - 88 * Elapsed / Duration);
    public Vector2 Supply(Item item) => Cart + new Vector2(item switch
    {
        Item.Log => -112, Item.Kit => 112, _ => 0
    }, 80);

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

public sealed class Escort(int side)
{
    public int Side { get; } = side;
    public Vector2 ArcherAt { get; private set; } = new(640 + side * 250, 408);
    public Vector2 Wall => ArcherAt + new Vector2(0, -95);
    public Vector2 Carrier { get; private set; } = new(640, 548);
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
        if (Deployed && Barricade < 40 && Vector2.Distance(position, Wall) <= 54)
        {
            if (item is not (Item.Log or Item.Kit)) return false;
            Barricade = Math.Min(40, Barricade + (item == Item.Kit ? 40 : 20));
            return true;
        }
        return false;
    }

    internal bool Advance(Vector2 cart, int tick, List<Effect> events)
    {
        ArcherAt = cart + new Vector2(Side * 250, -140);
        Carrier = Vector2.Lerp(cart, Wall, Math.Min(1, tick / (2f * Siege.TickRate)));
        if (!Deployed && tick >= 2 * Siege.TickRate)
        {
            Deployed = true;
            Barricade = 40;
            events.Add(new(Sound.Hammer, Wall));
        }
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

    public bool AtDeparture(Worker worker) => HasCaravan && !Rebuilding && Road == null && worker.Count == 0 &&
        Pads.Any(p => p.Job == Job.Caravan && Vector2.Distance(worker.Position, p.At) <= 46);

    private bool TryDepart(Func<Seat, Command> command)
    {
        if (!Crew.Any(w => AtDeparture(w) && command(w.Seat).A)) return false;
        Road = new();
        Throws.Clear();
        foreach (var worker in Crew)
        {
            departurePositions[worker.Seat] = worker.Position;
            worker.Position = Road.Cart + new Vector2((worker.Seat.Number - 2.5f) * 72, -98);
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
            worker.Position = Vector2.Clamp(worker.Position + input.Move * worker.Speed,
                new(104, 180), new(1176, 665));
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
                if (!escort.Supply(worker.Cargo, worker.Position)) continue;
                Events.Add(new(worker.Cargo == Item.Arrows ? Sound.Unload : Sound.Hammer, worker.Position));
                if (--worker.Count == 0) worker.Cargo = Item.None;
                worker.Delivered++;
                return;
            }
            return;
        }
        foreach (var item in CaravanGoods)
        {
            if (CaravanStock(item) == 0 || Vector2.Distance(worker.Position, road.Supply(item)) > 40) continue;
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
