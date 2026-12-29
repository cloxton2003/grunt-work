using System.Numerics;

namespace GruntWork.Core;

public enum RoadStop { None, Tree, Bridge }
public enum Formation { Flanks, Vanguard, Ring }

public readonly record struct Rockfall(Vector2 Position, int Remaining)
{
    public const int Warning = 2 * Siege.TickRate;
    public float Progress => 1 - (float)Remaining / Warning;
}

public sealed class Expedition
{
    public const int Interval = 5 * Siege.TickRate;
    // Distances are measured in marching steps. Combat continues while the column is stopped.
    public const int FirstStop = 6 * Siege.TickRate;
    public const int Ambush = 13 * Siege.TickRate;
    public const int Crossing = 23 * Siege.TickRate;
    public const int Length = 32 * Siege.TickRate;
    public const int BridgeCost = 2;
    public const int SearchTicks = Siege.TickRate / 2;
    public const int Scroll = 3120;
    public int Elapsed { get; private set; }
    public int Distance { get; private set; }
    public float Progress => (float)Distance / Length;
    public bool Arrived => Distance == Length && Integrity > 0;
    public int Integrity { get; private set; } = 100;
    public bool SecondLeg { get; }
    public int Work { get; private set; }
    public int WorkRequired { get; }
    public int Planks { get; private set; }
    public bool Searched { get; private set; }
    public Escort[] Escorts { get; }
    public RoadStop Stop
    {
        get
        {
            if (!SecondLeg && Distance == FirstStop && Work < WorkRequired) return RoadStop.Tree;
            if (Distance == Crossing && Planks < BridgeCost) return RoadStop.Bridge;
            return RoadStop.None;
        }
    }
    public Formation Formation => Distance switch
    {
        >= Ambush and < Ambush + Interval => Formation.Ring,
        >= Ambush - 2 * Siege.TickRate and < Crossing + 6 * Siege.TickRate => Formation.Vanguard,
        _ => Formation.Flanks
    };

    // Alternate the two delivery routes, leaving the other side clear for runners.
    public Rockfall? FallingRock
    {
        get
        {
            int steps = Distance - (Ambush + Interval);
            if (!SecondLeg || steps < 0 || steps >= 2 * Rockfall.Warning) return null;
            return steps < Rockfall.Warning
                ? new(new(518, 432), Rockfall.Warning - steps)
                : new(new(778, 463), 2 * Rockfall.Warning - steps);
        }
    }

    public Expedition(int crewSize = 1, bool secondLeg = false)
    {
        SecondLeg = secondLeg;
        WorkRequired = 4 + Math.Min(crewSize, 4);
        Escorts = [new(-1, crewSize), new(1, crewSize)];
        foreach (var escort in Escorts) escort.FormUp(this, start: true);
    }

    public Vector2 Cart => new(640 + 36 * MathF.Sin(Progress * MathF.Tau * 2), 580 - 72 * Progress);
    public Vector2 Boar => Cart - new Vector2(0, 161);
    public float SceneryY(int landmark) => (Distance - landmark) * (float)Scroll / Length;
    public Vector2 Tree => new(640, 204 + SceneryY(FirstStop));
    public Vector2 Bridge => new(640, 232 + SceneryY(Crossing));
    // Funnel the crew onto the deck as the repaired crossing moves under them.
    public float RoadMargin => 274 + 138 * Math.Clamp(Math.Min(Bridge.Y - 232, 850 - Bridge.Y) / 100, 0, 1);
    public Vector2 Salvage => Bridge + new Vector2(-188, 48);
    public Vector2 Camp => new(SecondLeg ? 1025 : 255, 420 + SceneryY(11 * Siege.TickRate));
    public bool CampInReach => !Searched && Camp.Y is >= 185 and <= 660;
    public bool AtWagon(Vector2 position)
    {
        var offset = position - Cart;
        return Math.Abs(offset.X) <= 104 && offset.Y is >= -88 and <= 60;
    }

    public Vector2 Supply(Item item) => Cart + (item switch
    {
        Item.Log => new Vector2(-61, -53),
        Item.Kit => new Vector2(61, -53),
        Item.Arrows => new Vector2(0, -4),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    });

    public bool CanTake(Item item) => item switch
    {
        Item.Arrows => true,
        Item.Log => Stop == RoadStop.Bridge || Escorts.Any(e => e.NeedsRepair),
        Item.Kit => Integrity < 100 || Escorts.Any(e => e.NeedsRepair),
        _ => false
    };

    internal void Search() => Searched = true;
    internal void Clear(int amount) => Work = Math.Min(WorkRequired, Work + amount);

    internal bool Build(Vector2 position)
    {
        if (Stop != RoadStop.Bridge || Vector2.Distance(position, Bridge) > 76) return false;
        Planks++;
        return true;
    }

    internal int Repair(int amount)
    {
        int restored = Math.Min(amount, 100 - Integrity);
        Integrity += restored;
        return restored;
    }

    internal void Advance(List<Effect> events)
    {
        Elapsed++;
        if (Stop == RoadStop.None) Distance++;
        if (Distance == Ambush) events.Add(new(Sound.Horn, Cart));
        foreach (var escort in Escorts)
        {
            escort.FormUp(this);
            int breaches = escort.Advance(this, events);
            Integrity = Math.Max(0, Integrity - breaches * 10);
        }
    }
}
