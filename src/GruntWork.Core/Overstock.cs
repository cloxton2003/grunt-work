using System.Numerics;

namespace GruntWork.Core;

public readonly record struct StockPickup(Vector2 Origin, Item Item, int Count, int Experience);

// One frozen courtyard per clear. The inventory transaction happens once, not on draw frames.
public sealed class WaveTally(IReadOnlyList<StockPickup> pickups, int startingXp, int startingLevel)
{
    public IReadOnlyList<StockPickup> Pickups { get; } = pickups;
    public int StartingXp { get; } = startingXp;
    public int StartingLevel { get; } = startingLevel;
    public int TotalXp { get; } = pickups.Sum(p => p.Experience);
    public int Age { get; internal set; }
    public const int Duration = 2 * Siege.TickRate;
}

public sealed partial class Siege
{
    public int Experience { get; private set; }
    // Match the capacity high-water mark so dropping a seat cannot cash in a cheaper level.
    public int ExperienceRequired => CostAt(PickTarget);
    public int CostAt(int picks) => Math.Max(1, PeakCrew) * (3 + Math.Max(0, picks - (LastWave - 1)) / 5);
    public (int Picks, int Remaining) Settle(int picks, int xp)
    {
        while (picks < PickLimit && xp >= CostAt(picks))
        {
            xp -= CostAt(picks);
            picks++;
        }
        return (picks, picks == PickLimit ? 0 : xp);
    }
    public int PickTarget { get; private set; }
    public int PickLimit => Endless ? int.MaxValue : LastWave - 1;
    public bool MaxLevel => PickTarget >= PickLimit || Cheats.HasFlag(Cheat.SuperGrunts);

    // Count raw ingredients, dividing the cost of a batch between its products.
    public static int ResourceCost(Item item)
    {
        if (item == Item.None) return 0;
        var recipe = Array.Find(Recipes, r => r.Product == item);
        if (recipe == null) return 1;
        return (ResourceCost(recipe.First) + ResourceCost(recipe.Second)) / recipe.Yield;
    }

    internal WaveTally CollectOverstock()
    {
        List<StockPickup> pickups = [];
        foreach (var pad in Pads)
        {
            if (!Active(pad)) continue;
            if (pad.Job == Job.Input && pad.Machine is Machine machine)
            {
                Collect(pad.At, machine.Recipe.First, machine.Stock);
                machine.KeepFirst(machine.Recipe.First);
                if (machine.Recipe.Second != Item.None)
                {
                    Collect(pad.At, machine.Recipe.Second, machine.Stock);
                    machine.KeepFirst(machine.Recipe.Second);
                }
            }
            else if (pad.Job is Job.Gather or Job.Output)
                Collect(pad.At, pad.Item, Reserve, pad.Machine);
        }

        var tally = new WaveTally(pickups, Experience, PickTarget);
        int total = Experience + tally.TotalXp;
        (PickTarget, Experience) = Settle(PickTarget, total);
        return tally;

        // Keep one unit per slot for the next shift. Returns share their pickup's slot.
        void Collect(Vector2 at, Item item, int[] stock, Machine? output = null)
        {
            int index = (int)item;
            int count = stock[index] + (output?.Stock[index] ?? 0) - 1;
            if (count <= 0) return;
            if (output != null && output.Stock[index] > 0)
            {
                stock[index] = 0;
                output.Stock[index] = 1;
            }
            else stock[index] = 1;
            pickups.Add(new(at, item, count, count * ResourceCost(item)));
        }
    }
}
