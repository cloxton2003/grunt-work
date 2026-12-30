namespace GruntWork.Core;

public sealed partial class Worker
{
    public bool Has(Perk id) => Level(id) > 0;
    public int Bonus(Perk id) => Catalog.Get(id).Step * Level(id);
    public int TradeProgress(Trade trade) =>
        Catalog.Perks.Count(p => p.Trade == trade && p.Tier == Tier.Trade && Has(p.Id));
    public int Masteries => Catalog.Perks.Count(p => p.Tier == Tier.Mastery && Has(p.Id));
    public bool Mastered(Trade trade) => Has(Catalog.Mastery(trade).Id);
    public int NextLevel => Picks + 2;
    public Upgrade? SignatureUpgrade
    {
        get
        {
            if (Character.Affinity is not Trade trade || !Mastered(trade)) return null;
            var evolution = Catalog.Perks.FirstOrDefault(p => p.Trade == trade && p.Tier == Tier.Evolution && Has(p.Id));
            return evolution ?? Catalog.Mastery(trade);
        }
    }
    public string AbilityDetail => SignatureUpgrade is { } active ? $"{active.Name}: {active.Detail}" : Character.Detail;
    internal int RallySlots;
    private int harvestCount;
    internal bool DoubleHarvest(Random random)
    {
        harvestCount++;
        if (Has(Perk.Mother) && harvestCount % Bonus(Perk.Mother) == 0) return true;
        if (Has(Perk.Luck)) return random.Next(Bonus(Perk.Luck)) == 0;
        return Character.Talent == Talent.Lucky && random.Next(6) == 0;
    }

    internal int ArrowBatches;
    public int Capacity => Math.Max(Count, CapacityFor(Cargo)); // Keep cargo when a rally expires.
    public int CapacityFor(Item item)
    {
        if (cheats.HasFlag(Cheat.UnionRules)) return 1;
        if (cheats.HasFlag(Cheat.BottomlessPockets)) return 10;
        int specific = item switch
        {
            Item.Ore or Item.Iron => Bonus(Perk.Grip),
            Item.Log => Bonus(Perk.Timber),
            _ => 0
        };
        return 2 + Bonus(Perk.Back) + Bonus(Perk.Bag) + Bonus(Perk.Heavy) + Bonus(Perk.Warehouse) + specific + RallySlots;
    }

    public float Pace => Character.Pace * (1 + (Bonus(Perk.Boots) + Bonus(Perk.Fleet)) / 100f);
    public float Speed => 6.5f * Pace * (Count == 0 ? 1 + Bonus(Perk.Light) / 100f : 1) *
        (Sprint > 0 ? 1.38f : 1) * (cheats.HasFlag(Cheat.GruntRush) ? 2 : 1);
    public int ThrowRange => cheats.HasFlag(Cheat.HotPotato) || Has(Perk.Cannon) ? Catalog.Get(Perk.Cannon).Step
        : Has(Perk.Toss) ? 460 : Character.Talent is Talent.Porter or Talent.Captain ? 345 : 230;
    public int PiercingShots => Has(Perk.Heads) ? 1 + TradeProgress(Trade.Defender) / 2 : 0;
    public int Repair => Siege.GateRepair + Bonus(Perk.Patch) + Bonus(Perk.Tools);
    public int SmeltSeconds
    {
        get
        {
            if (Has(Perk.Furnace)) return 0; // Instant conversion happens at pickup, never in transit.
            if (Has(Perk.Smelt)) return Bonus(Perk.Smelt);
            return Character.Talent == Talent.Furnace ? Recruit.CoalSeconds : 0;
        }
    }
    public int SpikesPerKit => Has(Perk.Thorns) ? Bonus(Perk.Thorns)
        : Character.Talent is Talent.Trapper or Talent.Guardian ? 2 : 0;
    public int DeliverySprint(bool full) =>
        ((full ? 18 : 0) + Siege.TickRate * Bonus(Perk.Sprint)) * (100 + Bonus(Perk.Experienced)) / 100;

    internal float GatherRate(Item item)
    {
        int bonus = Bonus(Perk.Efficient);
        if (item == Item.Log) bonus += Bonus(Perk.Axe);
        if (item == Item.Ore) bonus += Bonus(Perk.Pickaxe);
        if (item is Item.Ore or Item.Tar) bonus += Bonus(Perk.Resourceful);
        return 1 + bonus / 100f;
    }
}

// Keep supplier bonuses with the ingredient, not whoever is standing at the bench later.
internal readonly record struct Contribution(int Speed, bool Echo, Worker? Stitch);

public sealed partial class Machine
{
    private readonly Queue<Contribution> first = new(), second = new();
    private Queue<Contribution> Inputs(Item item) => item == Recipe.First ? first : second;
    internal void Supply(Item item, Worker worker)
    {
        var queue = Inputs(item);
        while (queue.Count < Stock[(int)item]) queue.Enqueue(default); // Initial stock has no supplier.
        int speed = worker.Bonus(Perk.Busy) + worker.Bonus(Perk.Craftsman);
        if (item == Item.Ore) speed += worker.Bonus(Perk.Bellows);
        queue.Enqueue(new(speed, worker.Has(Perk.Echo), worker.Has(Perk.Stitch) ? worker : null));
        Stock[(int)item]++;
    }

    internal void KeepFirst(Item item)
    {
        var queue = Inputs(item);
        if (!queue.TryDequeue(out var kept)) return;
        queue.Clear();
        queue.Enqueue(kept);
    }

    internal float SupplyRate => 1 + Math.Max(first.TryPeek(out var a) ? a.Speed : 0,
        second.TryPeek(out var b) ? b.Speed : 0) / 100f;

    internal int Consume()
    {
        Stock[(int)Recipe.First]--;
        first.TryDequeue(out var a);
        if (Recipe.Second != Item.None) Stock[(int)Recipe.Second]--;
        second.TryDequeue(out var b);
        int yield = Recipe.Yield;
        if (Recipe.Product == Item.Iron && a.Echo) yield++;
        if (Recipe.Product == Item.Arrows)
        {
            if (a.Stitch != null && ++a.Stitch.ArrowBatches % Catalog.Get(Perk.Stitch).Step == 0) yield++;
            if (b.Stitch != null && b.Stitch != a.Stitch && ++b.Stitch.ArrowBatches % Catalog.Get(Perk.Stitch).Step == 0) yield++;
        }
        return yield;
    }
}
