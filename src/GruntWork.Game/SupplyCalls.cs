using GruntWork.Core;

namespace GruntWork.Game;

internal readonly record struct SupplyCall(Item Item, Pad Destination);

// One shared voice channel for the couch. A different shortage can get through
// while the previous material is on cooldown, even if both towers are empty.
internal sealed class SupplyCalls
{
    private readonly Dictionary<Item, int> nextCall = [];
    private Siege? siege;
    private int elapsed, nextCheck;

    public SupplyCall? Step(Siege world)
    {
        if (siege != world)
        {
            siege = world;
            nextCall.Clear();
            elapsed = nextCheck = 0;
        }
        elapsed++;
        if (world.Clock < 3 * Siege.TickRate || world.Cleared || world.Health <= 0 || elapsed < nextCheck)
            return null;
        nextCheck = elapsed + Siege.TickRate;
        foreach (var (item, destination) in Shortages(world))
        {
            if (elapsed < nextCall.GetValueOrDefault(item)) continue;
            nextCall[item] = elapsed + 24 * Siege.TickRate;
            nextCheck = elapsed + 7 * Siege.TickRate;
            return new(item, destination);
        }
        return null;
    }

    private static IEnumerable<(Item, Pad)> Shortages(Siege world)
    {
        var active = world.Pads.Where(world.Active);
        var tower = active.Where(p => p.Job == Job.Tower && !world.Tower(p.Side).Building.Disabled)
            .MinBy(p => world.Tower(p.Side).Ammo);
        if (tower != null && world.Tower(tower.Side).Ammo <= 6)
            yield return (Item.Arrows, tower);
        if (world.Health < world.MaxHealth / 2 && active.FirstOrDefault(p => p.Job == Job.Gate) is Pad gate)
            yield return (Item.Kit, gate);

        foreach (var pad in active)
        {
            if (pad.Job != Job.Input || pad.Machine is not Machine machine || machine.Jammed > 0 ||
                machine.Building.Disabled || !machine.Fits(world.Capacity) || machine.Stock[(int)machine.Recipe.Product] >= 3) continue;
            var recipe = machine.Recipe;
            if (recipe.Product == Item.Kit && world.Health >= world.MaxHealth) continue;
            if (recipe.Product == Item.Oil && world.Traps.Count > 0) continue;
            if (machine.Stock[(int)recipe.First] <= 1) yield return (recipe.First, pad);
            if (recipe.Second != Item.None && machine.Stock[(int)recipe.Second] <= 1)
                yield return (recipe.Second, pad);
        }
        if (world.Traps.Count == 0 && active.FirstOrDefault(p => p.Job == Job.Trap) is Pad trap &&
            active.Any(p => p.Job == Job.Output && p.Item == Item.Oil && world.Available(p) > 0))
            yield return (Item.Oil, trap);
    }
}
