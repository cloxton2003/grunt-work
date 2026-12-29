using System.Numerics;

namespace GruntWork.Core;

public sealed class Archer(int side)
{
    public static Vector2 Dock(int side) => new(640 + side * 265, 266);
    public Vector2 Bow => new(Dock(Side).X, 143);
    public Building Building { get; } = new(Dock(side));
    public int Side { get; } = side;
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

public sealed class Enemy(Foe type, int lane, float hp, float speed, int damage)
{
    public Foe Type { get; } = type;
    public int Lane { get; } = lane;
    public float Max { get; } = hp;
    public float Life = hp;
    public float Incoming;
    public int Damage { get; } = damage;
    public float Speed { get; } = speed;
    public bool Boss => Type >= Foe.Ram;
    public bool Heavy => Boss || Type == Foe.Ogre;
    public int Windup => Heavy ? 106 : 75;
    public int Attack, Hits, Phase;
    public float Distance = 0;
    public Vector2 Position => new(640 + Lane * (1 - .62f * Distance), Boss ? 139 + 53 * Distance : 89 + 101 * Distance);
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
        if (Cheats.HasFlag(Cheat.Hounds)) plan = plan with { Pack = "HH" };
        if (Cheats.HasFlag(Cheat.Ogreload)) plan = plan with { Pack = "OO" };
        return plan;
    }
    private readonly Random random;
    private readonly Queue<(int Tick, Enemy Target, float Damage)> arrows = new();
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
        scheduled = 0;
        // Without preparation there are no negative clock ticks to queue the opening pair.
        if (Clock == -1) PreviewArrivals(0);
    }

    public void Next()
    {
        Packing = EndsLeg;
        if (!Practice && !Packing) Wave++;
        arrows.Clear();
        Incoming = null;
        RallyTicks = RallyCharge = 0;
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
            if (arrival.Unit.Boss) Events.Add(new(Sound.Boss, new(640, 100)));
        }
        var leader = Enemies.Find(e => e.Boss);
        if (leader?.Type == Foe.Captain && Clock % 480 == 0)
        {
            Spawn(Foe.Shield, 145);
            Spawn(Foe.Shield, -145);
        }
        if (leader?.Type == Foe.King && leader.Phase < 2 && leader.Life / leader.Max <= (2 - leader.Phase) / 3f)
        {
            leader.Phase++;
            Spawn(leader.Phase == 1 ? Foe.Ogre : Foe.Shield, -185);
            Spawn(Foe.Hound, 185);
            Events.Add(new(Sound.Boss, leader.Position));
        }
    }

    // Show scheduled enemies outside tower and trap range for one second.
    private void PreviewArrivals(int tick)
    {
        if (tick == 660 && Plan.Boss is Foe boss)
            approaching.Enqueue((tick, CreateEnemy(boss, 0)));
        if (scheduled >= groups) return;
        int spacing = (Duration - 530) / groups;
        int due = scheduled * spacing;
        if (Plan.Interval > 0) due = scheduled / 3 * spacing * 3 + scheduled % 3 * Math.Min(Plan.Interval, spacing);
        // Give the crew a breather before the second half.
        if (Wave >= 3 && scheduled * 2 >= groups) due += 120;
        if (tick < due) return;
        int side = scheduled % 2 == 0 ? 1 : -1;
        if (Wave % 3 == 0 && scheduled % 3 == 1) side = -1;
        int index = 2 * scheduled % Plan.Pack.Length;
        approaching.Enqueue((tick, CreateEnemy(Catalog.Unit(Plan.Pack[index]), side * random.Next(115, 314))));
        approaching.Enqueue((tick, CreateEnemy(Catalog.Unit(Plan.Pack[index + 1]), -side * random.Next(115, 314))));
        scheduled++;
    }

    private void Shoot(Archer tower)
    {
        if (tower.Recoil > 0) tower.Recoil--;
        if (tower.Building.Disabled) return;
        if (tower.Cooldown > 0) tower.Cooldown--;
        bool volley = tower.Charge > 0;
        if (!volley && (tower.Ammo == 0 || tower.Cooldown > 0)) return;
        int piercing = tower.Pierce;
        int damageBonus = volley ? tower.VolleyBonus : BaseBonus(Perk.Archers);
        int shots = volley ? 2 + tower.Charge * 2 + piercing : 1;
        var origin = tower.Bow;
        bool crossfire = Campaign && Crew.Count <= 2;
        for (int i = 0; i < shots; i++)
        {
            Enemy? target = null;
            float priority = -1;
            foreach (var enemy in Enemies)
            {
                int lane = enemy.Lane * tower.Side;
                if (enemy.Life <= enemy.Incoming || !crossfire && lane < -100 && enemy.Distance < .86f) continue;
                float score = enemy.Distance + (lane >= 0 ? .22f : 0) + (enemy.Boss ? .14f : 0);
                if (score > priority) { target = enemy; priority = score; }
            }
            if (target == null) break;
            if (i == 0)
            {
                if (volley) { tower.Charge = 0; tower.Pierce = tower.VolleyBonus = 0; }
                else if (!Cheats.HasFlag(Cheat.UnlimitedAmmo)) tower.Ammo--;
                tower.Cooldown = (int)Math.Round((tower.Building.Damaged ? 54 : 36) / (1 + BaseBonus(Perk.Bows) / 100f));
                tower.Recoil = 14;
            }
            float damage = (volley ? 2 : 1) * (1 + damageBonus / 100f) * (target.Type == Foe.Shield && i >= piercing ? .5f : 1);
            target.Incoming += damage;
            arrows.Enqueue((Clock + ArrowFlight, target, damage));
            Events.Add(new(Sound.Volley, origin, target.Position - new Vector2(0, 22)));
        }
    }

    private void Burn()
    {
        if (Traps.Count > 0 && FireTicks == 0)
        {
            float range = .76f - .08f * Math.Min(3, Traps.Peek());
            int crowd = 0;
            foreach (var e in Enemies)
                if (e.Distance >= range && e.Life > 0 && (++crowd >= 2 || e.Heavy || e.Distance >= 1))
                {
                    FireLevel = Traps.Dequeue();
                    FireTicks = 90 + FireLevel * 30;
                    Events.Add(new(Sound.Oil, new(640, 175)));
                    break;
                }
        }
        if (FireTicks <= 0) return;
        if (FireTicks % 30 == 0)
            foreach (var enemy in Enemies) if (enemy.Distance >= .76f - .08f * Math.Min(3, FireLevel)) enemy.Life -= 4;
        FireTicks--;
    }

    private void Advance(Enemy enemy)
    {
        if (enemy.Distance < 1)
        {
            float charge = enemy.Type == Foe.Ram && enemy.Distance > .68f ? 3 : 1;
            enemy.Distance = Math.Min(1, enemy.Distance + enemy.Speed * charge);
            return;
        }
        enemy.Attack += Enraged ? 4 : 1 + enemy.Phase;
        if (enemy.Attack < enemy.Windup) return;
        enemy.Hits++;
        if (Spikes > 0)
        {
            enemy.Life -= 5;
            Spikes--;
        }
        enemy.Attack = enemy.Type == Foe.Troll && enemy.Hits % 3 != 0 ? 68 : 0;
        if (enemy.Type == Foe.Sapper)
        {
            var target = Machines[enemy.Lane > 0 ? 0 : 1];
            target.Jammed = 2 * TickRate;
            Events.Add(new(Sound.Forge, new(target.Recipe.X, target.Recipe.Y)));
        }
        int hit = enemy.Damage * (Enraged ? 3 : 1);
        if (!Cheats.HasFlag(Cheat.InvincibleGate))
            DamageGate(hit);
        Events.Add(new(Sound.Hit, enemy.Position));
    }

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
        while (arrows.TryPeek(out var hit) && hit.Tick <= Clock)
        {
            arrows.Dequeue();
            hit.Target.Life -= hit.Damage;
            hit.Target.Incoming -= hit.Damage;
        }
        if (Clock < Duration) Muster();
        else Enemies.RemoveAll(e => !e.Boss && e.Life > 0);
        foreach (var tower in Towers) Shoot(tower);
        Burn();
        foreach (var enemy in Enemies)
        {
            if (enemy.Life > 0) Advance(enemy);
            if (enemy.Life > 0) continue;
            if (Endless) Score += enemy.Boss ? 250 : 10;
            Events.Add(new(Sound.Break, enemy.Position, new(enemy.Boss ? 1 : 0, 0)));
        }
        Enemies.RemoveAll(e => e.Life <= 0);
        if (Clock >= Duration && Enemies.Count == 0)
        {
            Cleared = true;
            if (Endless && Health > 0) Score += 1000;
            Events.Add(new(Sound.Horn, new(640, 200)));
            if (Practice) Next();
        }
    }
}
