using GruntWork.Core;

namespace GruntWork.Game;

internal readonly record struct SupplyCall(Item Item, Pad Destination);

// Leave room for the wave warning and the players talking to one another.
internal sealed class SupplyCalls
{
    private readonly HashSet<Item> requested = [];
    private Siege? siege;
    private int nextCheck;

    public SupplyCall? Step(Siege world)
    {
        if (siege != world || world.Clock == 0)
        {
            siege = world;
            requested.Clear();
            nextCheck = 12 * Siege.TickRate;
        }
        if (world.Clock < nextCheck || requested.Count >= 2 || world.Cleared || world.Health <= 0)
            return null;
        nextCheck = world.Clock + Siege.TickRate;
        foreach (var (item, destination) in Shortages(world))
        {
            if (!requested.Add(item)) continue;
            nextCheck = world.Clock + 20 * Siege.TickRate;
            return new(item, destination);
        }
        return null;
    }

    private static IEnumerable<(Item, Pad)> Shortages(Siege world)
    {
        var active = world.Pads.Where(world.Active);
        if (world.Health < world.MaxHealth / 2 && active.FirstOrDefault(p => p.Job == Job.Gate) is Pad gate)
            yield return (Item.Kit, gate);
        if (world.Stones == 0 && world.Active(world.Catapult) && world.Enemies.Any(e => e.StoneWorthy))
            yield return (Item.Ore, world.Catapult);
        var tower = active.FirstOrDefault(p => p.Job == Job.Tower &&
            world.Tower(p.Side) is { Ammo: 0, Charge: 0, Building.Disabled: false });
        if (tower != null) yield return (Item.Arrows, tower);

        foreach (var pad in active)
        {
            if (pad.Job != Job.Input || pad.Machine is not Machine machine || machine.Jammed > 0 ||
                machine.Building.Disabled || !machine.Fits(world.Capacity) || machine.Stock[(int)machine.Recipe.Product] >= 3) continue;
            var recipe = machine.Recipe;
            if (recipe.Product == Item.Kit && !world.NeedsKit) continue;
            if (recipe.Product == Item.Oil && world.Traps.Count > 0) continue;
            if (machine.Stock[(int)recipe.First] == 0) yield return (recipe.First, pad);
            if (recipe.Second != Item.None && machine.Stock[(int)recipe.Second] == 0)
                yield return (recipe.Second, pad);
        }
        if (world.Traps.Count == 0 && active.FirstOrDefault(p => p.Job == Job.Trap) is Pad trap &&
            active.Any(p => p.Job == Job.Output && p.Item == Item.Oil && world.Available(p) > 0))
            yield return (Item.Oil, trap);
    }
}
