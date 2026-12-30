using GruntWork.Core;
using Microsoft.Xna.Framework;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Rectangle Pallet = new(17, 81, 387, 268),
        Bin = new(437, 88, 385, 272),
        Cart = new(10, 469, 391, 303),
        Anvil = new(873, 453, 370, 345);

    private void Dock(Siege world, Pad pad)
    {
        int x = (int)pad.At.X, y = (int)pad.At.Y;
        d.YardAnchor(x, y, pad.Job is Job.Input or Job.Output or Job.Gather ? StationScale : YardScale);
        if (pad.Job == Job.Gate)
        {
            if (world.GateNeedsKit) KitMarker(x, y - 12);
            if (world.Rebuilding) Goods(Item.Log, x - 32, y - 12, 14);
            return;
        }
        bool near = false, blocked = false;
        foreach (var worker in world.Crew)
        {
            if (System.Numerics.Vector2.DistanceSquared(worker.Position, pad.At) >= 105 * 105) continue;
            if (pad.Job == Job.Output || world.Accepts(pad, worker.Cargo)) near = true;
            else if (worker.Cargo != Item.None && (worker.Cargo == pad.Item ||
                pad.Job == Job.Input && worker.Cargo == pad.Machine?.Recipe.Second))
                blocked = true;
        }
        switch (pad.Job)
        {
            case Job.Catapult:
                DrawCatapult(world, x, y, near);
                break;
            case Job.Tower:
                var building = world.Tower(pad.Side).Building;
                if (building.Burning) FireMarker(building, x, y);
                if (blocked) d.Label("FULL", Perch(world.Map, pad.Side).X, y - 34, 2, Red);
                return;
            case Job.Caravan:
                CaravanDock(world, x, y, world.Crew.Any(w => world.Accepts(pad, w.Cargo)));
                return;
            case Job.Input:
                ReceivingBin(pad.Machine!, world.Capacity, x, y);
                if (near) Glint(x, y - 31);
                break;
            case Job.Output:
                int amount = world.Available(pad);
                d.Sprite(docks, Pallet, x, y - 2, 85, 47);
                if (amount > 0)
                {
                    Stack(pad.Item, amount, x, y - 14, 15);
                    d.Label(amount.ToString(), x, y - 1, 2);
                    if (near) Glint(x, y - 31);
                }
                break;
            case Job.Gather:
                Source(pad, x, y, world.Map);
                if (pad.Item == Item.Ore && world.Crew.Any(w => w.Has(Perk.Furnace) &&
                    System.Numerics.Vector2.DistanceSquared(w.Position, pad.At) < 180 * 180))
                {
                    Nameplate(x, y - 104, "RAW ORE", 88);
                    Nameplate(x, y + 31, "IRON", 66);
                }
                if (world.Available(pad) > 0) d.Label("+" + world.Available(pad), x, y - 23, 2);
                return;
            case Job.Trap:
                OilLift(x, y, world.Traps.Count, 3 + world.BaseBonus(Perk.Reservoir), world.Map == Keep.Mudwall);
                if (near) Glint(x - 29, y - 24);
                break;
        }
        if (blocked) d.Label("FULL", x, y - 53, 2, Red);
    }

    private void OilLift(int x, int y, int stock, int capacity, bool drawStructure)
    {
        // Anchor the receiving box, not the center of the overhanging crane.
        if (drawStructure)
        {
            Shadow(x, y + 17, 46, 8);
            d.Sprite(oilLift, oilLift.Bounds, x - 20, y - 94, 164, 236);
        }
        if (stock > 0) Stack(Item.Oil, stock, x, y - 25, 13);
        for (int i = 0; i < capacity; i++)
        {
            int slot = x + 7 * (2 * i - capacity + 1);
            d.Oval(slot, y - 5, 6, 5, Black);
            if (i < stock) d.Oval(slot, y - 5, 4, 3, Red);
        }
        if (drawStructure) d.SignText("OIL LIFT", x, y + 6, 60);
        else Nameplate(x, y + 14, "OIL LIFT", 84);
    }

    private void CaravanDock(Siege world, int x, int y, bool lit)
    {
        Shadow(x, y + 9, 46, 11);
        d.Sprite(docks, Cart, x, y - 12, 96, 72);
        d.Label(world.CanDepart ? "NORTH" : $"AFTER WAVE {world.DepartureWave}", x, y + 16, 2, Gold);
        d.Panel(x - 95, y - 84, 190, 36, lit ? Gold : 0xbf854c);
        int slot = x - 78;
        foreach (var item in Siege.CaravanGoods)
        {
            int count = world.CaravanStock(item);
            Goods(item, slot, y - 66, 12);
            int capacity = Siege.CaravanCapacity(item);
            d.Label($"{count}/{capacity}", slot + 29, y - 73, 2,
                count == capacity ? Gold : Cream);
            slot += item == Item.Arrows ? 69 : 56;
        }
    }

    private void ReceivingBin(Machine machine, int capacity, int x, int y)
    {
        var recipe = machine.Recipe;
        d.Sprite(docks, Bin, x, y - 6, 85, 51);
        bool pair = recipe.Second != Item.None;
        Ingredient(recipe.First, pair ? x - 18 : x);
        if (pair) Ingredient(recipe.Second, x + 18);

        void Ingredient(Item item, int u)
        {
            int count = machine.Stock[(int)item];
            int size = pair ? 12 : 15;
            if (count == 0)
            {
                d.Opacity = .55f;
                Goods(item, u, y - 19, size);
                d.Opacity = 1;
            }
            else Stack(item, count, u, y - 19, size);
            d.Label(count.ToString(), u, y - 3, 2, count == capacity ? Gold : Cream);
        }
    }

    private void Stack(Item item, int amount, int x, int y, int size)
    {
        if (amount >= 2) Goods(item, x - size / 2, y - 4, size);
        if (amount >= 4) Goods(item, x + size / 3, y - 12, size);
        Goods(item, x + (amount >= 2 ? size / 3 : 0), y, size);
    }

    private void Source(Pad pad, int x, int y, Keep map)
    {
        var item = pad.Item;
        var (art, name) = item switch
        {
            Item.Log => (Logs, "WOOD"),
            Item.Ore => (Mine, "ORE"),
            Item.Tar => (TarVat, "TAR"),
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };
        int center = item == Item.Tar ? x : x - pad.Inward * 14;
        if (map == Keep.Mudwall) d.Sprite(stations, art, center, y - 58, 170, item == Item.Log ? 87 : 110);
        if (map == Keep.Bogkeep && item == Item.Tar) center -= 65;
        StandingSign(center + pad.Inward * 94, y - 44, name, item == Item.Log ? 66 : 52);
        if (item is Item.Log or Item.Ore)
        {
            var offset = (pad.WorkTarget - pad.At) / StationScale;
            d.Sprite(stations, item == Item.Log ? Stump : Boulder, x + offset.X, y + offset.Y, 67, 46);
        }
    }

    private void Glint(int x, int y)
    {
        int size = 5 + Wave(3, 8);
        d.Line(x - size, y, x + size, y, 2, Cream);
        d.Line(x, y - size, x, y + size, 2, Cream);
    }
}
