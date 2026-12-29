using System.Numerics;

namespace GruntWork.Core;

public sealed class Raider(Foe type, Vector2 origin, int arrival)
{
    public Foe Type { get; } = type;
    public Vector2 Position { get; internal set; } = origin;
    internal Vector2 Origin { get; } = origin;
    internal int Arrival { get; } = arrival;
    internal int Life { get; set; } = type == Foe.Hound ? 1 : 2;
    internal int HitAt { get; set; } = -1;
}

public sealed class Escort(int side, int crewSize)
{
    public int Side { get; } = side;
    public Vector2 ArcherAt { get; private set; }
    public Vector2 GuardAt { get; private set; }
    public int Ammo { get; private set; } = crewSize <= 2 ? 3 : 5;
    public int MaxShield => ShieldCapacity;
    private const int ShieldCapacity = 2;
    public int Shield { get; private set; } = ShieldCapacity;
    public bool NeedsRepair => Shield < MaxShield;
    public bool Braced { get; private set; }
    private readonly List<Raider> raiders = [];
    public IReadOnlyList<Raider> Raiders => raiders;
    public const int SniperStrength = 3;
    public int SniperLife { get; private set; }
    public Vector2 Ledge { get; private set; }
    private int sniperHit = -1, incoming = -1;

    internal void FormUp(Expedition road, bool start = false)
    {
        var (bow, shield) = road.Formation switch
        {
            Formation.Vanguard => (new Vector2(Side * 160, -148), new Vector2(Side * 135, -250)),
            Formation.Ring => (new Vector2(Side * 155, -55), new Vector2(Side * 274, Side * 75 - 98)),
            _ => (new Vector2(Side * 200, -108), new Vector2(Side * 298, -166 + Side * 29))
        };
        ArcherAt = start ? road.Cart + bow : Vector2.Lerp(ArcherAt, road.Cart + bow, .065f);
        // The shield bearer plants their feet for contact, then catches up to the column.
        if (!Braced)
            GuardAt = start ? road.Cart + shield : Vector2.Lerp(GuardAt, road.Cart + shield, .065f);
    }

    internal bool Supply(Item item, Vector2 position)
    {
        if (item == Item.Arrows && Ammo <= 2 && Vector2.Distance(position, ArcherAt) <= 54)
        {
            Ammo += 6;
            return true;
        }
        if (item is not (Item.Log or Item.Kit) || !NeedsRepair || Vector2.Distance(position, GuardAt) > 54)
            return false;
        Shield = item == Item.Kit ? MaxShield : Shield + 1;
        return true;
    }

    internal int Advance(Expedition road, List<Effect> events)
    {
        int phase = (road.Elapsed - 1) % Expedition.Interval;
        if (phase == 0 && Expedition.Length - road.Distance >= Expedition.Interval - 1)
            SendPack(road);
        int breaches = CliffAmbush(road, events);
        Braced = false;
        for (int i = raiders.Count - 1; i >= 0; i--)
        {
            var raider = raiders[i];
            if (phase == raider.HitAt) raider.Life--;
            if (raider.Life == 0 || phase == raider.Arrival)
            {
                if (raider.Life > 0) breaches += Strike(road, events);
                raiders.RemoveAt(i);
                continue;
            }
            var direction = Vector2.Normalize(raider.Origin - GuardAt);
            raider.Position = Vector2.Lerp(raider.Origin, GuardAt + direction * 36, (float)phase / raider.Arrival);
            if (raider.Arrival - phase < Siege.TickRate && Shield > 0) Braced = true;
        }
        if (Ammo > 0 && phase >= Siege.TickRate && (phase - Siege.TickRate) % 36 == 0)
            Shoot(road, phase, events);
        return breaches;
    }

    private void SendPack(Expedition road)
    {
        int wave = (road.Elapsed - 1) / Expedition.Interval;
        bool flank = (wave + (Side > 0 ? 1 : 0)) % 2 == 0;
        float edge = 640 + Side * 455;
        // Stagger contact so a late delivery can still stop the back of the pack.
        const int last = Expedition.Interval - 1;
        raiders.Add(new(Foe.Knight, new(640 + Side * 256, 97), last - 60));
        raiders.Add(new(Foe.Hound, new(edge, flank ? 575 : 205), last - 40));
        if (crewSize >= 3) raiders.Add(new(Foe.Shield, new(640 + Side * 350, 110), last - 20));
        if (crewSize >= 4 && wave >= 4 && flank) raiders.Add(new(Foe.Hound, new(edge, 340), last));
    }

    private int CliffAmbush(Expedition road, List<Effect> events)
    {
        int age = road.Distance - Expedition.Ambush;
        if (age == 0) SniperLife = SniperStrength;
        if (age == Expedition.Interval) SniperLife = 0;
        Ledge = new(640 + Side * 500, 215 + road.SceneryY(Expedition.Ambush) * .65f);
        if (road.Elapsed == sniperHit && SniperLife > 0) SniperLife--;
        if (SniperLife > 0 && (age == Siege.TickRate || age == 3 * Siege.TickRate))
        {
            incoming = road.Elapsed + Siege.ArrowFlight;
            events.Add(new(Sound.Volley, Ledge - new Vector2(0, 52), GuardAt - new Vector2(0, 24)));
        }
        return road.Elapsed == incoming ? Strike(road, events) : 0;
    }

    private void Shoot(Expedition road, int phase, List<Effect> events)
    {
        Vector2 aim;
        if (SniperLife > 0)
        {
            sniperHit = road.Elapsed + Siege.ArrowFlight;
            aim = Ledge - new Vector2(0, 52);
        }
        else
        {
            int impact = phase + Siege.ArrowFlight;
            var target = raiders.Find(raider => raider.Arrival >= impact);
            if (target == null) return;
            target.HitAt = impact;
            aim = target.Position - new Vector2(0, 22);
        }
        Ammo--;
        events.Add(new(Sound.Volley, ArcherAt - new Vector2(0, 32), aim));
    }

    private int Strike(Expedition road, List<Effect> events)
    {
        bool breached = Shield == 0;
        if (!breached) Shield--;
        events.Add(new(Sound.Hit, breached ? road.Cart : GuardAt));
        return breached ? 1 : 0;
    }
}
