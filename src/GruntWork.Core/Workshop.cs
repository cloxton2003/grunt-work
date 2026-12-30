using System.Numerics;

namespace GruntWork.Core;

public enum Item { None, Log, Ore, Iron, Arrows, Kit, Tar, Oil }
public enum Job { Gather, Input, Output, Tower, Gate, Trap, Caravan, Catapult }
public enum Sound
{
    Chop, Mine, Pickup, Forge, Craft, Unload, Volley, Oil, Hit, Lock, Boss, Horn, Break, Scoop, Hammer,
    Bind, Stir, Impact, WaveStart, Splash, Quench, GatePatch, Drum, Launch, Whistle, Shatter, Stomp, Crush
}
public readonly record struct Effect(Sound Sound, Vector2 Position, Vector2 Target = default)
{
    public int? OperatorSeat { get; init; }
}
public record Recipe(Item Product, Item First, Item Second, int Yield, int Wave, int X, int Y, int Side = 1);
public record Pad(Job Job, Vector2 At, Item Item = Item.None, Machine? Machine = null, int Side = 0, int Unlock = 1)
{
    // Stumps and boulders face into the yard, including on mirrored maps.
    public int Inward => At.X < 640 ? 1 : -1;
    public Vector2 WorkTarget => Item is Item.Log or Item.Ore
        ? At + new Vector2(Inward * 38, -9)
        : At;

    // The rear of the mine remains a raw-ore source even for a solo Living Furnace.
    public Item PickupFor(Worker worker) =>
        Item == Item.Ore && worker.Has(Perk.Furnace) && worker.Position.Y >= At.Y - 45 ? Item.Iron : Item;

    public bool CanGatherAt(Vector2 position)
    {
        if (Job != Job.Gather) return false;
        var nearest = At;
        if (Item is Item.Log or Item.Ore)
        {
            // Extend the original reach across the pile and down to the front prop.
            var back = At + new Vector2(-Inward * 32, -48);
            var front = new Vector2(WorkTarget.X, At.Y);
            nearest = Vector2.Clamp(position, Vector2.Min(back, front), Vector2.Max(back, front));
        }
        else if (Item == Item.Tar)
        {
            // Inset the vat's sides slightly to leave a gap beside the wood stump.
            const int halfWidth = 74 - Siege.GatherRadius;
            const int height = 102 - Siege.GatherRadius;
            nearest = Vector2.Clamp(position, At + new Vector2(-halfWidth, -height), At + new Vector2(halfWidth, 0));
        }
        return Vector2.DistanceSquared(position, nearest) <= Siege.GatherRadius * Siege.GatherRadius;
    }
}

public sealed partial class Worker(Seat seat, Cheat cheats = Cheat.None)
{
    public Seat Seat { get; } = seat;
    public Vector2 Position { get => Seat.Position; set => Seat.Position = value; }
    public Vector2 Motion;
    public int Facing = 1;
    public Item Cargo;
    public bool HasWater { get; internal set; }
    public int Count, Sprint;
    public Pad? Focus;
    public Building? Repairing { get; internal set; }
    internal bool UsedKitThisStop;
    internal bool StowedThisStop;
    public bool Stopped => Stumble == 0 && Motion.LengthSquared() < .01f;
    public float Progress;
    public const float Contact = .76f;
    public float Stroke { get; internal set; }
    public int[] Skills { get; } = new int[Catalog.Perks.Length];
    public Recruit Character => Seat.Character;
    public int Level(Perk perk) => cheats.HasFlag(Cheat.SuperGrunts)
        ? (Catalog.Get(perk).Tier is Tier.Trade or Tier.Mastery ? 1 : 0) : Skills[(int)perk] + (Character.Specialty == perk ? 1 : 0);
    public int Stumble, NoticeTicks, SmeltTicks, RunningTicks, GiftTicks, Passes;
    public string Notice = "";
    public void Say(string message)
    {
        Notice = message;
        NoticeTicks = 65;
    }
    public int Gathered, Delivered, Volleys, Restored, Oil;
    public int StonesLoaded { get; internal set; }
    public int KitsUsed { get; internal set; }
    public int Picks => Skills.Sum();
}

public sealed partial class Machine(Recipe recipe)
{
    public Recipe Recipe { get; } = recipe;
    public Building Building { get; } = new(new(recipe.X, recipe.Y));
    public int Jammed;
    public int[] Stock { get; } = new int[8];
    public float Progress;
    public bool Ready => Stock[(int)Recipe.First] > 0 && (Recipe.Second == Item.None || Stock[(int)Recipe.Second] > 0);
    public bool Fits(int capacity) => Stock[(int)Recipe.Product] + Recipe.Yield <= capacity;
}

public sealed partial class Siege
{
    public static readonly Recipe[] Recipes =
    [
        new(Item.Iron, Item.Ore, Item.None, 1, 1, 836, 566, -1),
        new(Item.Arrows, Item.Log, Item.Iron, 2, 1, 640, 386),
        new(Item.Kit, Item.Log, Item.Iron, 1, 2, 1020, 386, -1),
        new(Item.Oil, Item.Tar, Item.Log, 1, 3, 260, 386)
    ];
    public List<Worker> Crew { get; } = [];
    private static readonly Pad Gate = new(Job.Gate, new(640, 265), Unlock: 2);
    public List<Pad> Pads { get; } = [
        new(Job.Gather, new(98,596),Item.Log), new(Job.Gather,new(1182,596),Item.Ore),
        new(Job.Gather,new(270,596),Item.Tar,Unlock:3),
        new(Job.Tower,Archer.Dock(-1),Item.Arrows,Side:-1), new(Job.Tower,Archer.Dock(1),Item.Arrows,Side:1),
        Gate, new(Job.Trap,new(697,265),Item.Oil,Unlock:3)
    ];
    public Machine[] Machines { get; } = Recipes.Select(r => new Machine(r)).ToArray();
    public int[] Reserve { get; } = new int[8];
    public const int CaravanLimit = 6;
    public static int CaravanCapacity(Item item) => item == Item.Arrows ? 24 : CaravanLimit;
    public static ReadOnlySpan<Item> CaravanGoods => [Item.Arrows, Item.Log, Item.Kit];
    private readonly Dictionary<Item, int> caravan = [];
    public int CaravanStock(Item item) => caravan.GetValueOrDefault(item);
    public int Capacity => 6 + 2 * Math.Max(0, PeakCrew - 2) + BaseBonus(Perk.Storage);
    private int PeakCrew;
    private int turn;
    private void Setup()
    {
        Pads.Add(Catapult);
        const int dockOffset = 66;
        foreach (var machine in Machines)
        {
            var r = machine.Recipe;
            Pads.Add(new(Job.Input, new(r.X - dockOffset * r.Side, r.Y), r.First, machine, Unlock: r.Wave));
            Pads.Add(new(Job.Output, new(r.X + dockOffset * r.Side, r.Y), r.Product, machine, Unlock: r.Wave));
        }
        if (HasCaravan)
            Pads.Add(new(Job.Caravan, new(640, 600)));

        int staged = Crew.Count <= 2 ? 3 : 2;
        Machines[0].Stock[(int)Item.Ore] = staged;
        Machines[1].Stock[(int)Item.Log] = staged;
        Machines[1].Stock[(int)Item.Iron] = 1;
        Machines[1].Stock[(int)Item.Arrows] = 1;
    }

    public void Add(Seat seat)
    {
        int[] starts = [634, 352, 738, 534, 976, 1074];
        seat.Position = new(starts[seat.Number], seat.Number % 2 == 0 ? 494 : 519);
        Crew.Add(new(seat, Cheats));
        PeakCrew = Math.Max(PeakCrew, Crew.Count);
    }
    public void Remove(Seat seat)
    {
        var worker = Crew.Single(w => w.Seat == seat);
        Return(worker);
        Crew.Remove(worker);
    }
    private void Return(Worker w)
    {
        Reserve[(int)w.Cargo] += w.Count;
        w.SmeltTicks = 0;
        w.Count = 0;
        w.Cargo = Item.None;
    }

    public bool Active(Pad pad) => pad.Job == Job.Caravan
        ? HasCaravan && !FinalBase && (BaseNumber == 1 || EndsLeg)
        : Wave >= pad.Unlock || HasCaravan;
    public int Available(Pad pad) => Reserve[(int)pad.Item] + (pad.Machine?.Stock[(int)pad.Item] ?? 0);
    public bool Accepts(Pad pad, Item item) => Active(pad) && pad.Job switch
    {
        Job.Input when pad.Machine is Machine m => (item == m.Recipe.First || item != Item.None && item == m.Recipe.Second)
            && m.Stock[(int)item] < Capacity,
        Job.Tower => item == Item.Arrows && Tower(pad.Side).Room(Magazine),
        Job.Catapult => item == Item.Ore && Stones < StoneCapacity,
        Job.Gate => Rebuilding && item == Item.Log && Health < RebuildTarget,
        Job.Trap => item == Item.Oil && Traps.Count < 3 + BaseBonus(Perk.Reservoir),
        Job.Caravan => CaravanGoods.Contains(item) && CaravanStock(item) < CaravanCapacity(item),
        _ => false
    };

    private void Move(Worker w, Vector2 move)
    {
        move = TerrainMotion(w, move);
        w.Motion = move;
        if (w.Stumble > 0) move = Vector2.Zero;
        if (ImpactTicks > 0 && Vector2.DistanceSquared(w.Position, Impact) < BlastRadius * BlastRadius)
            move *= .55f;
        if (BrewTicks > 0) move *= 1.22f;
        if (RallyTicks > 0) move *= 1.2f + rallyBoost + (w.RallySlots > 0 ? .1f : 0);
        if (Health < MaxHealth * .4f && Supported(w, Perk.Wind)) move *= 1 + Catalog.Get(Perk.Wind).Step / 100f;
        if (w.Sprint > 0) w.Sprint--;
        if (move.X != 0) w.Facing = Math.Sign(move.X);
        var position = Vector2.Clamp(w.Position + move * w.Speed, new(48, 253), new(1232, 670));
        foreach (var machine in Machines)
        {
            var center = new Vector2(machine.Recipe.X, machine.Recipe.Y - 12);
            if (!HasCaravan && machine.Recipe.Wave > Wave) continue;
            position = Outside(position, center, 28);
        }
        w.Position = Outside(position, Well, WellRadius);
    }

    private static Vector2 Outside(Vector2 position, Vector2 center, int radius)
    {
        var delta = position - center;
        if (delta.LengthSquared() >= radius * radius) return position;
        return center + (delta == Vector2.Zero ? Vector2.UnitY : Vector2.Normalize(delta)) * radius;
    }

    public const int DropRadius = 54;
    public const int GatherRadius = 42;

    private void Transfer(Worker w)
    {
        if (!w.HasWater && w.Stopped && Vector2.DistanceSquared(w.Position, Well) <= WaterReach * WaterReach)
        {
            w.HasWater = true;
            w.Say("WATER READY");
            Events.Add(new(Sound.Scoop, Well));
        }
        w.Repairing = null;
        if (!w.Stopped) w.UsedKitThisStop = false;
        w.Stroke = 0;
        Pad? focus = null;
        float nearest = float.MaxValue;
        foreach (var pad in Pads)
        {
            if (!Active(pad)) continue;
            float distance = Vector2.Distance(w.Position, pad.At);
            if (pad.Job is not (Job.Gather or Job.Output))
            {
                if (distance <= DropRadius + w.Bonus(Perk.Reach) && Accepts(pad, w.Cargo))
                {
                    Deposit(w, pad);
                    w.Focus = null;
                    w.Progress = w.Stroke = 0;
                    return;
                }
                continue;
            }
            bool inReach = pad.Job == Job.Gather
                ? pad.CanGatherAt(w.Position)
                : distance < (w.Focus == pad ? 45 : 36);
            if (distance < nearest && inReach)
            {
                nearest = distance;
                focus = pad;
            }
        }
        if (RepairNearby(w)) return;
        if (w.Focus != focus) { w.Focus = focus; w.Progress = w.Stroke = 0; }
        if (focus == null) return;
        if (w.Motion.Length() > .42f) { w.Progress = 0; return; }
        bool gathering = focus.Job == Job.Gather;
        Item pickup = focus.PickupFor(w);
        bool swap = w.Count > 0 && w.Cargo != pickup;
        if (!swap && w.Count >= w.CapacityFor(focus.Item) || !gathering && Available(focus) == 0)
        {
            w.Progress = 0;
            return;
        }
        int item = (int)focus.Item;
        bool harvest = gathering && Reserve[item] == 0;
        float duration = 13;
        if (harvest)
        {
            float support = Supported(w, Perk.Help) ? Catalog.Get(Perk.Help).Step / 100f : 0;
            duration = 38 / (w.GatherRate(focus.Item) + support + rallyBoost);
        }
        else if (!gathering)
        {
            if (w.Has(Perk.Bag) && w.Stopped) duration = 1;
            else if (w.Has(Perk.Stocked)) duration /= w.Bonus(Perk.Stocked);
        }
        float previous = w.Progress;
        w.Progress += 1 / (duration + (swap ? 17 : 0));
        if (harvest)
        {
            if (previous < Worker.Contact && w.Progress >= Worker.Contact)
                Events.Add(new(focus.Item switch
                {
                    Item.Log => Sound.Chop,
                    Item.Ore => Sound.Mine,
                    _ => Sound.Scoop
                }, focus.WorkTarget) { OperatorSeat = w.Seat.Number });
            w.Stroke = w.Progress;
        }
        if (w.Progress < .999f) return;
        w.Progress = w.Stroke = 0;
        if (swap) Return(w);
        int space = w.CapacityFor(focus.Item) - w.Count;
        int gain;
        if (harvest)
        {
            int bonus = focus.Item switch { Item.Log => w.Level(Perk.Lumber), Item.Ore => w.Level(Perk.Vein), _ => 0 };
            bool lucky = w.DoubleHarvest(surprises);
            int haul = (1 + bonus) * (lucky ? 2 : 1) * (Cheats.HasFlag(Cheat.GoldenTouch) ? 2 : 1);
            gain = Math.Min(space, haul);
            if (lucky && w.Has(Perk.Luck)) Reserve[item] += haul - gain;
            if (lucky) w.Say("JACKPOT!");
            w.Gathered += gain;
        }
        else
        {
            gain = Math.Min(space, Available(focus));
            int returned = Math.Min(gain, Reserve[item]);
            Reserve[item] -= returned;
            if (focus.Machine != null) focus.Machine.Stock[item] -= gain - returned;
        }
        w.Cargo = pickup;
        if (pickup != focus.Item && w.Has(Perk.Echo)) Reserve[(int)Item.Iron] += gain;
        w.Count += gain;
        if (!harvest) Events.Add(new(Sound.Pickup, w.Position));
    }

    private void Deposit(Worker w, Pad pad, bool thrown = false)
    {
        int amount = 0;
        while (amount < w.Count && Accepts(pad, w.Cargo))
        {
            switch (pad.Job)
            {
                case Job.Caravan: caravan[w.Cargo] = CaravanStock(w.Cargo) + 1; break;
                case Job.Catapult: Stones++; w.StonesLoaded++; break;
                case Job.Input when pad.Machine is Machine m: m.Supply(w.Cargo, w); break;
                case Job.Tower:
                    Tower(pad.Side).Load(Magazine, w.PiercingShots, w.Bonus(Perk.Sharp));
                    if (w.Has(Perk.Chain)) Tower(-pad.Side).Load(Magazine, 0);
                    w.Volleys++;
                    break;
                case Job.Gate:
                    int repair = Math.Min(RebuildTarget - Health, LogRepair);
                    Health += repair;
                    w.Restored += repair;
                    break;
                case Job.Trap: Traps.Enqueue(w.Level(Perk.Fire) + w.Level(Perk.Pyro)); w.Oil++; break;
            }
            amount++;
        }
        if (Practice && pad.Job == Job.Input)
        {
            if (w.Cargo == Item.Ore) suppliedForge = true;
            if (pad.Machine?.Recipe.Product == Item.Arrows)
            {
                if (w.Cargo == Item.Iron) suppliedIron = true;
                if (w.Cargo == Item.Log) suppliedLogs = true;
            }
        }
        // Only the tower that received the delivery counts, not Chain Fire's mirrored load.
        if (pad.Job == Job.Tower && amount > 0) Encore(Tower(pad.Side), w);
        // Reach is measured at the tower base, but the archer catches the bundle above it.
        var destination = pad.Job == Job.Tower ? Tower(pad.Side).Bow : pad.At;
        int flights = thrown ? 1 : amount;
        for (int i = 0; i < flights; i++)
            Throws.Add((w.Position, destination, w.Cargo, -4 * i));

        bool fullStack = amount == w.Capacity;
        w.Count -= amount;
        if (w.Count == 0)
        {
            w.Cargo = Item.None;
            w.SmeltTicks = 0;
        }
        w.Delivered += amount;
        w.Sprint = w.DeliverySprint(fullStack);
        if (thrown && Crew.Count == 1 && w.Has(Perk.Relay))
            w.Sprint = Math.Max(w.Sprint, w.Bonus(Perk.Relay) * TickRate);
        Events.Add(new(pad.Job == Job.Gate ? Sound.GatePatch : Sound.Unload, destination));
    }

    private void Process(Machine m)
    {
        var r = m.Recipe;
        if (m.Jammed > 0)
        {
            m.Jammed--;
            return;
        }
        if ((!HasCaravan && r.Wave > Wave) || m.Building.Disabled || !m.Ready || !m.Fits(Capacity)) return;
        float rate = Crew.Count <= 2 ? 1.55f : 1;
        rate *= m.SupplyRate * m.Building.Integrity / (float)Building.Full;
        if (OvertimeTicks > 0) rate *= 2;
        if (NightShift) rate *= 2;
        if (RallyTicks > 0) rate *= 1.5f;
        m.Progress += Cheats.HasFlag(Cheat.IndustrialRevolution) ? 1 : rate / 225;
        if (m.Progress < 1) return;
        int output = (int)r.Product;
        int produced = m.Consume();
        int stored = Math.Min(produced, Capacity - m.Stock[output]);
        m.Stock[output] += stored;
        Reserve[output] += produced - stored;
        m.Progress = 0;
        Events.Add(new(r.Product switch
        {
            Item.Iron => Sound.Forge,
            Item.Arrows => Sound.Bind,
            Item.Kit => Sound.Hammer,
            _ => Sound.Stir
        }, new(r.X, r.Y)));
    }

    private void Production(Func<Seat, Command> command)
    {
        YardEvents();
        foreach (var worker in Crew)
        {
            var input = command(worker.Seat);
            Traits(worker, input.Move);
            Move(worker, input.Move);
            if (input.A && worker.Count > 0 && worker.Stumble == 0) Toss(worker, input.Move);
        }
        for (int i = 0; i < Crew.Count; i++) Transfer(Crew[(i + turn) % Crew.Count]);
        turn = (turn + 1) % Crew.Count;
        // Throws and walk-ins share the same rally window, including its last tick.
        RallyBand();
        foreach (var machine in Machines) Process(machine);
    }
}
