using System.Numerics;

namespace GruntWork.Core;

public enum Item { None, Log, Ore, Iron, Arrows, Kit, Tar, Oil }
public enum Job { Gather, Input, Output, Work, Tower, Gate, Trap, Caravan }
public enum Sound { Chop, Mine, Pickup, Forge, Craft, Unload, Volley, Oil, Hit, Lock, Boss, Horn, Break, Scoop, Hammer, Bind, Stir, Anvil, Impact, WaveStart, Splash, Quench, GatePatch }
public readonly record struct Effect(Sound Sound, Vector2 Position, Vector2 Target = default)
{
    public int? OperatorSeat { get; init; }
}
public record Recipe(Item Product, Item First, Item Second, int Yield, int Wave, int X, int Y, int Side = 1);
public record Pad(Job Job, Vector2 At, Item Item = Item.None, Machine? Machine = null, int Side = 0, int Unlock = 1);

public sealed class Worker(Seat seat)
{
    public Seat Seat { get; } = seat;
    public Vector2 Position { get => Seat.Position; set => Seat.Position = value; }
    public Vector2 Motion;
    public int Facing = 1;
    public Item Cargo;
    public int Count, Sprint;
    public Pad? Focus;
    public Building? Repairing { get; internal set; }
    public bool Stopped => Stumble == 0 && Motion.LengthSquared() < .01f;
    public float Progress;
    public const float Contact = .76f;
    public float Stroke { get; internal set; }
    public int[] Skills { get; } = new int[Catalog.Perks.Length];
    public Recruit Character => Seat.Character;
    public int Level(Perk perk) => Skills[(int)perk] + (Character.Specialty == perk ? 1 : 0);
    public int Stumble, NoticeTicks, SmeltTicks, RunningTicks, GiftTicks, Passes;
    public string Notice = "";
    public void Say(string message)
    {
        Notice = message;
        NoticeTicks = 65;
    }
    public int Capacity => 2 + Level(Perk.Back);
    public float Speed => 6.5f * Character.Pace * (1 + .13f * Level(Perk.Boots)) * (Sprint > 0 ? 1.38f : 1);
    public int Gathered, Delivered, Worked, Volleys, Restored, Oil;
    public int Picks => Skills.Sum();
}

public sealed class Machine(Recipe recipe)
{
    public Recipe Recipe { get; } = recipe;
    public Building Building { get; } = new(new(recipe.X, recipe.Y));
    public int Jammed;
    public int[] Stock { get; } = new int[8];
    public float Progress;
    public float[] Work { get; } = new float[6];
    public float Bonus;
    public bool Ready => Stock[(int)Recipe.First] > 0 && (Recipe.Second == Item.None || Stock[(int)Recipe.Second] > 0);
    public int Yield => Recipe.Yield + (int)MathF.Round(Bonus);
    public bool Fits(int capacity) => Stock[(int)Recipe.Product] + Yield <= capacity;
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
    public List<Pad> Pads { get; } = [
        new(Job.Gather, new(114,596),Item.Log), new(Job.Gather,new(1160,596),Item.Ore),
        new(Job.Gather,new(270,596),Item.Tar,Unlock:3),
        new(Job.Tower,Archer.Dock(-1),Item.Arrows,Side:-1), new(Job.Tower,Archer.Dock(1),Item.Arrows,Side:1),
        new(Job.Gate,new(583,265),Item.Kit,Unlock:2), new(Job.Trap,new(697,265),Item.Oil,Unlock:3)
    ];
    public Machine[] Machines { get; } = Recipes.Select(r => new Machine(r)).ToArray();
    public int[] Reserve { get; } = new int[8];
    public const int CaravanLimit = 6;
    public static ReadOnlySpan<Item> CaravanGoods => [Item.Arrows, Item.Log, Item.Kit];
    private readonly Dictionary<Item, int> caravan = [];
    public int CaravanStock(Item item) => caravan.GetValueOrDefault(item);
    public int Capacity => 6 + 2 * Math.Max(0, PeakCrew - 2);
    private int PeakCrew;
    private int turn;
    public int ChuteTimer { get; private set; }
    private void Setup()
    {
        foreach (var machine in Machines)
        {
            var r = machine.Recipe;
            Pads.Add(new(Job.Input, new(r.X - 79 * r.Side, r.Y), r.First, machine, Unlock: r.Wave));
            Pads.Add(new(Job.Output, new(r.X + 79 * r.Side, r.Y), r.Product, machine, Unlock: r.Wave));
            Pads.Add(new(Job.Work, new(r.X, r.Y + 60), Item.None, machine, Unlock: r.Wave));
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
        int[] starts = [634, 352, 738, 464, 976, 1074];
        seat.Position = new(starts[seat.Number], seat.Number % 2 == 0 ? 494 : 519);
        Crew.Add(new(seat));
        PeakCrew = Math.Max(PeakCrew, Crew.Count);
    }
    public void Remove(Seat seat)
    {
        var worker = Crew.Single(w => w.Seat == seat);
        Return(worker);
        Crew.Remove(worker);
        foreach (var machine in Machines) machine.Work[seat.Number] = 0;
    }
    private void Return(Worker w)
    {
        Reserve[(int)w.Cargo] += w.Count;
        w.SmeltTicks = 0;
        w.Count = 0;
        w.Cargo = Item.None;
    }

    public bool Active(Pad pad) => pad.Job == Job.Caravan ? HasCaravan && !FinalBase : Wave >= pad.Unlock || HasCaravan;
    public int Available(Pad pad) => Reserve[(int)pad.Item] + (pad.Machine?.Stock[(int)pad.Item] ?? 0);
    public bool Accepts(Pad pad, Item item) => Active(pad) && pad.Job switch
    {
        Job.Input when pad.Machine is Machine m => (item == m.Recipe.First || item != Item.None && item == m.Recipe.Second)
            && m.Stock[(int)item] < Capacity,
        Job.Tower => item == Item.Arrows && Tower(pad.Side).Room(Magazine),
        Job.Gate when Rebuilding => item is Item.Kit or Item.Log && Health < RebuildTarget,
        Job.Gate => item == Item.Kit && Health < MaxHealth + Armor,
        Job.Trap => item == Item.Oil && Traps.Count < 3,
        Job.Caravan => HasCaravan && CaravanGoods.Contains(item) && CaravanStock(item) < CaravanLimit,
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
        if (RallyTicks > 0) move *= 1.2f;
        if (w.Sprint > 0) w.Sprint--;
        if (move.X != 0) w.Facing = Math.Sign(move.X);
        var position = Vector2.Clamp(w.Position + move * w.Speed, new(48, 253), new(1232, 670));
        foreach (var machine in Machines)
        {
            var center = new Vector2(machine.Recipe.X, machine.Recipe.Y - 12);
            var delta = position - center;
            if (!HasCaravan && machine.Recipe.Wave > Wave) continue;
            if (delta.LengthSquared() < 33 * 33)
                position = center + (delta == Vector2.Zero ? Vector2.UnitY : Vector2.Normalize(delta)) * 33;
        }
        w.Position = position;
    }

    public const int DropRadius = 54;
    public const int GatherRadius = 42;

    private void Transfer(Worker w)
    {
        if (w.Focus?.Job != Job.Work && w.Repairing == null) w.Stroke = 0;
        Pad? focus = null;
        float nearest = float.MaxValue;
        foreach (var pad in Pads)
        {
            if (!Active(pad)) continue;
            float distance = Vector2.Distance(w.Position, pad.At);
            if (pad.Job is Job.Input or Job.Tower or Job.Gate or Job.Trap or Job.Caravan)
            {
                if (distance <= DropRadius + 15 * w.Level(Perk.Reach) && Accepts(pad, w.Cargo))
                {
                    Deposit(w, pad);
                    w.Repairing = null;
                    w.Focus = null;
                    w.Progress = w.Stroke = 0;
                    return;
                }
                continue;
            }
            bool inReach = pad.Job == Job.Gather
                ? distance <= GatherRadius
                : distance < (w.Focus == pad ? 45 : 36);
            if (distance < nearest && inReach)
            {
                nearest = distance;
                focus = pad;
            }
        }
        if (RepairNearby(w)) return;
        if (w.Focus != focus) { w.Focus = focus; w.Progress = w.Stroke = 0; }
        if (focus == null || focus.Job == Job.Work) return;
        if (w.Motion.Length() > .42f) { w.Progress = 0; return; }
        bool gathering = focus.Job == Job.Gather;
        bool swap = w.Count > 0 && w.Cargo != focus.Item;
        if (!swap && w.Count == w.Capacity || !gathering && Available(focus) == 0)
        {
            w.Progress = 0;
            return;
        }
        int item = (int)focus.Item;
        bool harvest = gathering && Reserve[item] == 0;
        float duration = harvest ? 38 : 13;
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
                }, focus.At) { OperatorSeat = w.Seat.Number });
            w.Stroke = w.Progress;
        }
        if (w.Progress < .999f) return;
        w.Progress = w.Stroke = 0;
        if (swap) Return(w);
        int space = w.Capacity - w.Count;
        int gain;
        if (harvest)
        {
            int bonus = focus.Item switch { Item.Log => w.Level(Perk.Lumber), Item.Ore => w.Level(Perk.Vein), _ => 0 };
            bool lucky = w.Level(Perk.Luck) > 0 && surprises.Next(3) == 0;
            gain = Math.Min(space, (1 + bonus) * (lucky ? 2 : 1));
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
        w.Cargo = focus.Item;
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
                case Job.Input when pad.Machine is Machine m: m.Stock[(int)w.Cargo]++; break;
                case Job.Tower:
                    Tower(pad.Side).Load(Magazine, w.Level(Perk.Heads));
                    w.Volleys++;
                    break;
                case Job.Gate:
                    if (Rebuilding)
                    {
                        int repair = Math.Min(RebuildTarget - Health, w.Cargo == Item.Log ? 15 : 30);
                        Health += repair;
                        w.Restored += repair;
                        break;
                    }
                    if (w.Level(Perk.Thorns) > 0) Spikes = Math.Min(9, Spikes + 3);
                    int before = Health;
                    Health = Math.Min(MaxHealth + Armor, Health + 30 + 15 * w.Level(Perk.Patch));
                    w.Restored += Health - before;
                    break;
                case Job.Trap: Traps.Enqueue(w.Level(Perk.Fire)); w.Oil++; break;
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
        int flights = thrown ? 1 : amount;
        for (int i = 0; i < flights; i++)
            Throws.Add((w.Position, pad.At, w.Cargo, -4 * i));

        bool fullStack = amount == w.Capacity;
        w.Count -= amount;
        if (w.Count == 0)
        {
            w.Cargo = Item.None;
            w.SmeltTicks = 0;
        }
        w.Delivered += amount;
        w.Sprint = (fullStack ? 18 : 0) + 75 * w.Level(Perk.Sprint);
        Events.Add(new(pad.Job == Job.Gate ? Sound.GatePatch : Sound.Unload, pad.At));
    }

    private void Process(Machine m)
    {
        var r = m.Recipe;
        if (m.Jammed > 0)
        {
            bool staffed = Crew.Any(w => w.Focus?.Machine == m && w.Focus.Job == Job.Work);
            m.Jammed = Math.Max(0, m.Jammed - (staffed ? 5 : 1));
            return;
        }
        if ((!HasCaravan && r.Wave > Wave) || m.Building.Disabled || !m.Ready || !m.Fits(Capacity)) return;
        float passive = (Crew.Count <= 2 ? 1.55f : 1) * (1 + .32f * Fort(Fortress.Gears));
        if (OvertimeTicks > 0) passive *= 2;
        if (RallyTicks > 0) passive *= 1.5f;
        float remaining = 1 - m.Progress;
        float stitch = 0;
        float work = passive / 225;
        int hands = 0;
        foreach (var w in Crew)
        {
            if (w.Focus?.Machine != m || w.Focus.Job != Job.Work) continue;
            float rate = 2 + .85f * w.Level(Perk.Hands);
            if (r.Product == Item.Iron) rate += 2 * w.Level(Perk.Bellows);
            if (Crew.Any(ally => ally != w && ally.Level(Perk.Rally) > 0
                && Vector2.DistanceSquared(ally.Position, w.Position) <= 150 * 150)) rate *= 1.5f;
            float effort = passive * rate / (225 * ++hands);
            work += effort;
            m.Work[w.Seat.Number] += effort;
            if (r.Product == Item.Arrows) stitch += effort * w.Level(Perk.Stitch);
        }
        // One operator supplies two thirds of a normal batch. Credit only work that fits.
        m.Bonus = Math.Min(Catalog.Perks[(int)Perk.Stitch].Cap,
            m.Bonus + 1.5f * stitch * Math.Min(1, remaining / work));
        m.Progress = Math.Min(1, m.Progress + work);
        if (m.Progress < 1 || !m.Fits(Capacity)) return;
        m.Stock[(int)r.First]--;
        if (r.Second != Item.None) m.Stock[(int)r.Second]--;
        m.Stock[(int)r.Product] += m.Yield;
        foreach (var w in Crew) if (m.Work[w.Seat.Number] > .03f) w.Worked++;
        Array.Clear(m.Work);
        m.Progress = m.Bonus = 0;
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
        RallyBand();
        for (int i = 0; i < Crew.Count; i++) Transfer(Crew[(i + turn) % Crew.Count]);
        foreach (var worker in Crew) WorkStroke(worker);
        turn = (turn + 1) % Crew.Count;
        if (Fort(Fortress.Chute) > 0 && ++ChuteTimer >= 600)
        {
            ChuteTimer = 0;
            if (Machines[0].Stock[(int)Item.Ore] < Capacity) Machines[0].Stock[(int)Item.Ore]++;
        }
        foreach (var machine in Machines) Process(machine);
    }

    private void WorkStroke(Worker worker)
    {
        if (worker.Focus is not { Job: Job.Work, Machine: Machine m } pad) return;
        if (m.Building.Disabled || m.Jammed == 0 && (!m.Ready || !m.Fits(Capacity)))
        {
            worker.Stroke = 0;
            return;
        }
        if (!Swing(worker)) return;
        Sound strike = m.Jammed > 0 ? Sound.Hammer : m.Recipe.Product switch
        {
            Item.Iron => Sound.Anvil,
            Item.Arrows => Sound.Bind,
            Item.Kit => Sound.Hammer,
            _ => Sound.Stir
        };
        Events.Add(new(strike, pad.At) { OperatorSeat = worker.Seat.Number });
    }

    private static bool Swing(Worker worker)
    {
        float previous = worker.Stroke;
        worker.Stroke = previous >= 1 ? 1f / 32 : previous + 1f / 32;
        return previous < Worker.Contact && worker.Stroke >= Worker.Contact;
    }
}
