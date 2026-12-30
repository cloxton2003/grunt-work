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
                d.Sprite(docks, Bin, x, y - 30, 64, 36);
                if (near) Glint(x, y - 49);
                break;
            case Job.Output:
                int amount = world.Available(pad);
                d.Sprite(docks, Pallet, x, y - 29, 64, 31);
                if (amount > 0)
                {
                    Goods(pad.Item, x - 9, y - 39, 13);
                    d.Oval(x + 13, y - 33, 14, 13, Black);
                    d.Text(amount.ToString(), x + 13, y - 41, 2, Cream, max: 22);
                    if (near) Glint(x, y - 59);
                }
                break;
            case Job.Gather:
                Source(world, pad, x, y);
                return;
            case Job.Trap:
                OilLift(x, y, world.Traps.Count, 3 + world.BaseBonus(Perk.Reservoir), world.Map == Keep.Mudwall);
                if (near) Glint(x - 43, y - 22);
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
        Nameplate(x, y - 22, "OIL LIFT", 96);
        ResourceBadge(x, y + 7, Item.Oil, stock, capacity);
    }

    private void CaravanDock(Siege world, int x, int y, bool lit)
    {
        Shadow(x, y + 9, 46, 11);
        d.Sprite(docks, Cart, x, y - 12, 96, 72);
        d.Label(world.CanDepart ? "NORTH" : $"AFTER WAVE {world.DepartureWave}", x, y + 16, 2, Gold);
        d.YardAnchor(x, y, StationScale);
        int slot = x - BadgeSpacing;
        foreach (var item in Siege.CaravanGoods)
        {
            int count = world.CaravanStock(item);
            int capacity = Siege.CaravanCapacity(item);
            ResourceBadge(slot, y - 76, item, count, capacity, count == capacity ? Gold : Cream);
            slot += BadgeSpacing;
        }
        if (lit) Glint(x, y - 47);
    }

    private void Source(Siege world, Pad pad, int x, int y)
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
        if (world.Map == Keep.Mudwall) d.Sprite(stations, art, center, y - 58, 170, item == Item.Log ? 87 : 110);
        // The painted vat in Bogkeep sits on the left edge of its gathering area.
        if (world.Map == Keep.Bogkeep && item == Item.Tar) center -= 48;
        if (item is Item.Log or Item.Ore)
        {
            var offset = (pad.WorkTarget - pad.At) / StationScale;
            d.Sprite(stations, item == Item.Log ? Stump : Boulder, x + offset.X, y + offset.Y, 67, 46);
        }

        bool furnace = item == Item.Ore && world.Crew.Any(w => w.Has(Perk.Furnace) &&
            System.Numerics.Vector2.DistanceSquared(w.Position, pad.At) < 180 * 180);
        if (furnace)
        {
            SourcePlate(center, y - 100, "RAW ORE", item, 144);
            SourcePlate(center, y + 4, "IRON", Item.Iron, 112);
        }
        else
        {
            int front = item == Item.Ore ? y + 4 : y - 10;
            SourcePlate(center, front, name, item, item == Item.Log ? 130 : 116);
        }

        int reserve = world.Available(pad);
        if (reserve > 0) d.Label("+" + reserve, center, y - 47, 2);
    }

    private void Glint(int x, int y)
    {
        int size = 5 + Wave(3, 8);
        d.Line(x - size, y, x + size, y, 2, Cream);
        d.Line(x, y - size, x, y + size, 2, Cream);
    }
}
