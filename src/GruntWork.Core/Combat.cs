using System.Numerics;

namespace GruntWork.Core;

public sealed class Archer(int side)
{
    public static Vector2 Dock(int side) => new(640 + side * 265, 266);
    public Vector2 Bow => new(Dock(Side).X, 143);
    public Building Building { get; } = new(Dock(side));
    public int Side { get; } = side;
    public bool ExtendedRally { get; internal set; }
    public int Ammo, Charge, Pierce, Cooldown, Recoil, VolleyBonus;
    public bool Room(int magazine) => Ammo < magazine || Charge < 4;
    public void Load(int magazine, int pierce, int damageBonus = 0)
    {
        Ammo = Math.Min(magazine, Ammo + 6);
        Charge = Math.Min(4, Charge + 1);
        Pierce += pierce;
        VolleyBonus = Math.Max(VolleyBonus, damageBonus);
    }
}

public sealed partial class Siege
{
    public const int TickRate = 54;
    public const int ArrowFlight = 14;
    public const int Armor = 60, Duration = 50 * 60;
    public int MaxHealth => Cheats.HasFlag(Cheat.GlassFortress) ? 1 : 160 + BaseBonus(Perk.Gate);
    public int Health;
    public int Magazine => 24;
    public Queue<int> Traps { get; } = new();
    public List<Enemy> Enemies { get; } = [];
    public Archer[] Towers { get; } = [new(-1), new(1)];
    public Archer Tower(int side) => Towers[side < 0 ? 0 : 1];
    public List<Effect> Events { get; } = [];
    public int Wave { get; private set; } = 1;
    public int Clock { get; private set; } = -600;
    public int FireTicks, FireLevel;
    public bool Practice { get; }
    public bool Relaxed { get; }
    public bool Cleared { get; private set; }
    public int LastWave => Catalog.Waves.Length;
    public bool Endless { get; }
    public bool FinalWave => !Endless && Wave == LastWave;
    public int Score { get; private set; }
    public Cheat Cheats { get; }
    public Assault Plan { get; private set; }
    public Assault PlanFor(int wave)
    {
        var plan = Catalog.Waves[(wave - 1) % Catalog.Waves.Length];
        if (Practice) plan = plan with { Pack = "KKKKISHH" };
        if (Cheats.HasFlag(Cheat.Hounds)) plan = plan with { Pack = "HH" };
        if (Cheats.HasFlag(Cheat.Ogreload)) plan = plan with { Pack = "OO" };
        return plan;
    }
    private readonly Random random;
    private readonly Queue<(int Tick, Enemy Unit)> approaching = new();
    public IReadOnlyCollection<(int Tick, Enemy Unit)> Approaching => approaching;
    private int scheduled, groups;
    private float pressure;
    public bool Enraged => Clock >= Duration + 240;
    public Siege(Party party, Mode mode, bool relaxed, int seed, Keep map = Keep.Mudwall, Cheat cheats = Cheat.None)
    {
        random = new(seed);
        surprises = new(seed ^ 619);
        Practice = mode == Mode.Practice;
        Endless = mode == Mode.Endless;
        Cheats = cheats;
        Health = MaxHealth;
        if (cheats.HasFlag(Cheat.MandatoryOvertime)) Clock = -1;
        if (cheats.HasFlag(Cheat.UnlimitedAmmo))
            foreach (var tower in Towers) tower.Ammo = Magazine;
        Campaign = mode == Mode.Campaign;
        Relaxed = relaxed;
        foreach (var seat in party.Members) Add(seat);
        Map = map;
        Catapult = new(Job.Catapult, new(Map == Keep.Frostfang ? 145 : 1135, 266), Item.Ore, Unlock: 4);
        ArrangeYard();
        Setup();
        Pressure();
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(Plan))]
    private void Pressure()
    {
        Plan = PlanFor(Wave);
        float[] factors = [1, 1.32f, 1.61f, 1.88f, 2.09f, 2.28f];
        pressure = factors[Crew.Count - 1] * (Relaxed ? .78f : 1);
        // Small crews run the whole supply chain between tower visits.
        if (Campaign) pressure *= Crew.Count switch { 1 => .65f, 2 => .82f, _ => 1f };
        // Repeat the boss rotation with rising pressure, not an ever-growing spawn queue.
        if (Endless && Wave > Catalog.Waves.Length)
            pressure *= Math.Min(5f, 1.5f + .05f * (Wave - Catalog.Waves.Length));
        groups = (int)MathF.Ceiling(Plan.Groups * pressure);
        if (Cheats.HasFlag(Cheat.DoubleTrouble)) groups *= 2;
        approaching.Clear();
        announced.Clear();
        ReactionTicks = 0;
        scheduled = 0;
        // Without preparation there are no negative clock ticks to queue the opening pair.
        if (Clock == -1) PreviewArrivals(0);
    }

    public void Next()
    {
        Packing = EndsLeg;
        if (!Practice && !Packing) Wave++;
        arrows.Clear();
        StoneTarget = null;
        ReloadTicks = 0;
        Incoming = null;
        DrumPhase = RallyTicks = RallyCharge = 0;
        foreach (var tower in Towers) tower.ExtendedRally = false;
        EndRally();
        StartDefenses();
        FireTicks = BrewTicks = OvertimeTicks = ImpactTicks = 0;
        foreach (var machine in Machines) machine.Jammed = 0;
        if (lastVote > 0 && lastVote == Wave - 1) IncidentTicks = TickRate * 4;
        else
        {
            Incident = "";
            IncidentTicks = 0;
        }
        Clock = Campaign ? -600 : -300;
        if (Cheats.HasFlag(Cheat.MandatoryOvertime)) Clock = -1;
        Cleared = false;
        if (Relaxed && !Cheats.HasFlag(Cheat.GlassFortress)) Health = Math.Min(MaxHealth + Armor, Health + 35);
        Pressure();
    }

    private Enemy CreateEnemy(Foe type, int lane)
    {
        (float life, float speed, int hit) = type switch
        {
            Foe.Knight => (3, .0017f, 5),
            Foe.Hound => (2, .0033f, 4),
            Foe.Shield => (4, .00136f, 7),
            Foe.Sapper => (4, .0018f, 3),
            Foe.Infantry => (6, .00132f, 11),
            Foe.FireArcher => (3, .00165f, 4),
            Foe.Engineer => (4, .00155f, 4),
            Foe.Engine => (9, 0, 0),
            Foe.Drummer => (3, .0013f, 3),
            Foe.Giant => (14, .00108f, 24),
            Foe.Ogre => (10, .00114f, 19),
            Foe.Ram => (45 * pressure, .0011f, 23),
            Foe.Troll => (48 * pressure, .00113f, 14),
            Foe.Captain => (54 * pressure, .00136f, 15),
            Foe.King => (74 * pressure, .00119f, 22),
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
        return new(type, lane, life, speed * (Relaxed ? .83f : 1), hit);
    }

    private void Spawn(Foe type, int lane)
    {
        if (Cheats.HasFlag(Cheat.Hounds)) type = Foe.Hound;
        if (Cheats.HasFlag(Cheat.Ogreload)) type = Foe.Ogre;
        Enemies.Add(CreateEnemy(type, lane));
    }

    private void Muster()
    {
        if (Clock == 0) Events.Add(new(Sound.WaveStart, new(640, 200)));
        while (approaching.TryPeek(out var arrival) && arrival.Tick <= Clock)
        {
            approaching.Dequeue();
            Enemies.Add(arrival.Unit);
            AnnounceThreat(arrival.Unit);
        }
    }

    // Show scheduled enemies outside tower and trap range for one second.
    private void PreviewArrivals(int tick)
    {
        if (tick == 660 && Plan.Boss is Foe boss)
            approaching.Enqueue((tick, CreateEnemy(boss, 0)));
        if (scheduled >= groups) return;
        if (tick < ArrivalTick(scheduled)) return;
        int side = scheduled % 2 == 0 ? 1 : -1;
        if (Wave % 3 == 0 && scheduled % 3 == 1) side = -1;
        int index = 2 * scheduled % Plan.Pack.Length;
        approaching.Enqueue((tick, CreateEnemy(Catalog.Unit(Plan.Pack[index]), side * random.Next(115, 314))));
        approaching.Enqueue((tick, CreateEnemy(Catalog.Unit(Plan.Pack[index + 1]), -side * random.Next(115, 314))));
        scheduled++;
    }

    // Split the available march time around a quiet stretch, not an extra delay
    // at the end that would push late groups beyond the horn.
    private const int Rest = 8 * TickRate;
    private int ArrivalTick(int group)
    {
        int pause = Wave >= 3 ? Rest : 0;
        int spacing = (Duration - 530 - pause) / groups;
        int due = group * spacing;
        if (Plan.Interval > 0)
            due -= group % 3 * Math.Max(0, spacing - Plan.Interval);
        return due + (group * 2 >= groups ? pause : 0);
    }

    public bool Regrouping => Wave >= 3 && scheduled == (groups + 1) / 2 && scheduled < groups &&
        Clock >= ArrivalTick(scheduled) - Rest && Clock < ArrivalTick(scheduled) - TickRate &&
        Enemies.Count == 0 && approaching.Count == 0 && Incoming == null;

    public void Tick(Func<Seat, Command> command)
    {
        Events.Clear();
        if (Health <= 0 || Cleared) return;
        if (Road is { } road)
        {
            Travel(road, command);
            return;
        }
        if (Rebuilding)
        {
            Production(command);
            if (Health >= RebuildTarget) FinishRebuild();
            return;
        }
        if (CanDepart && TryDepart(command)) return;
        Production(command);
        if (Packing) return;
        Clock++;
        int previewTick = Clock + TickRate;
        if (previewTick is >= 0 and < Duration) PreviewArrivals(previewTick);
        if (Clock < 0) return;
        Bombardment();
        if (ReactionTicks > 0) ReactionTicks--;
        ResolveArrows();
        if (Clock < Duration) Muster();
        else Enemies.RemoveAll(e => !e.Boss && e.Life > 0);
        AdvanceStone();
        var leader = Enemies.Find(e => e.Boss && e.Life > 0);
        if (leader != null) CommandBoss(leader);
        LaunchStone();
        foreach (var tower in Towers) Shoot(tower);
        Burn();
        March();
        if (Clock >= Duration && Enemies.Count == 0)
        {
            Cleared = true;
            if (Endless && Health > 0) Score += 1000;
            Events.Add(new(Sound.Horn, new(640, 200)));
            if (Practice) Next();
        }
    }
}
