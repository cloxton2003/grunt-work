using GruntWork.Core;
using Microsoft.Xna.Framework;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Rectangle Pallet = new(17, 81, 387, 268),
        Bin = new(437, 88, 385, 272), Barrel = new(895, 43, 305, 345),
        Cart = new(10, 469, 391, 303), Stump = new(432, 479, 386, 286),
        Anvil = new(873, 453, 370, 345);

    private void Dock(Siege world, Pad pad)
    {
        int x = (int)pad.At.X, y = (int)pad.At.Y;
        d.YardAnchor(x, y);
        bool take = pad.Job is Job.Gather or Job.Output;
        bool near = false, blocked = false;
        bool stocked = pad.Job != Job.Output || world.Available(pad) > 0;
        int markers = 0;
        foreach (var worker in world.Crew)
        {
            float distance = System.Numerics.Vector2.DistanceSquared(worker.Position, pad.At);
            bool close = pad.Job == Job.Gather ? distance <= Siege.GatherRadius * Siege.GatherRadius : distance < 105 * 105;
            bool accepts = world.Accepts(pad, worker.Cargo);
            bool useful = worker.Cargo == Item.None ? Suggested(world, worker) == pad : accepts;
            near |= close && (accepts || take && stocked || pad.Job == Job.Work);
            if (close && !accepts && !take && worker.Cargo != Item.None &&
                (worker.Cargo == pad.Item || pad.Job == Job.Input && worker.Cargo == pad.Machine?.Recipe.Second))
                blocked = true;
            if (!useful) continue;
            int slot = pad.Job == Job.Gather ? markers % 3 : markers;
            int offset = (slot % 2 == 1 ? -1 : 1) * ((slot + 1) / 2) * 16;
            if (pad.Job == Job.Gather)
                d.Mark(worker.Seat.Number, x + offset, y + (markers < 3 ? 13 : 30), 7);
            else
                d.Mark(worker.Seat.Number, x + offset, y + 26, 7);
            markers++;
        }
        if (pad.Job == Job.Caravan)
        {
            CaravanDock(world, x, y, markers > 0);
            return;
        }
        if (pad.Job == Job.Work)
        {
            Workbench(pad.Machine!, x, y, near);
            return;
        }

        int post = pad.Machine == null ? -1 : Math.Sign(x - pad.Machine.Recipe.X);
        if (pad.Job == Job.Gather) post = x > 640 ? -1 : 1;
        int signX = x + 26 * post;
        int signY = y - (pad.Job is Job.Tower or Job.Gate or Job.Trap ? 32 : 48);
        d.Rod(signX, signY, signX, y, 6, 0x784223);
        Shadow(x, pad.Job == Job.Gather ? y - 10 : y + 9, 40, 10);
        switch (pad.Job)
        {
            case Job.Input:
                ReceivingBin(pad.Machine!, world.Capacity, x, y);
                break;
            case Job.Output:
                int amount = world.Available(pad);
                d.Sprite(docks, Pallet, x, y - 2, 85, 47);
                if (amount == 0)
                {
                    Stamp(pad.Item, x, y - 10);
                }
                else
                {
                    Stack(pad.Item, amount, x, y - 14, 15);
                    if (near || markers > 0) Glint(x - 16 * post, y - 31);
                }
                d.Label(amount.ToString(), x, y - 1, 2, amount > 0 ? Cream : Muted);
                break;
            case Job.Gather:
                Source(pad.Item, x, y - 19);
                if (world.Available(pad) > 0) d.Label("+" + world.Available(pad), x, y - 23, 2);
                break;
            case Job.Tower:
                d.Sprite(docks, Barrel, x, y - 5, 44, 48);
                var tower = world.Tower(pad.Side);
                if (tower.Building.Damaged) RepairMarker(tower.Building, x + 43 * tower.Side, y);
                int ammo = tower.Ammo;
                if (ammo == 0) Stamp(Item.Arrows, x, y - 6);
                else Stack(Item.Arrows, 1 + ammo / 8, x, y - 28, 13);
                break;
            case Job.Gate:
                d.Sprite(docks, Bin, x, y - 3, 69, 41);
                Goods(Item.Kit, world.Rebuilding ? x - 13 : x, y - 15, 15);
                if (world.Rebuilding) Goods(Item.Log, x + 13, y - 15, 14);
                break;
            case Job.Trap:
                d.Sprite(docks, Pallet, x, y - 1, 72, 40);
                if (world.Traps.Count == 0) Stamp(Item.Oil, x, y - 11);
                else Stack(Item.Oil, world.Traps.Count, x, y - 17, 15);
                for (int i = 0; i < 3; i++)
                    d.Oval(x + 13 * (i - 1), y + 6, 5, 4, i < world.Traps.Count ? Red : Black);
                break;
        }
        DockSign(signX, signY, take, near || markers > 0);
        if (blocked) d.Label("FULL", signX, signY - 32, 2, Red);
    }

    private void CaravanDock(Siege world, int x, int y, bool lit)
    {
        Shadow(x, y + 9, 46, 11);
        d.Sprite(docks, Cart, x, y - 12, 96, 72);
        DockSign(x - 57, y - 10, false, lit);
        d.Label(world.CanDepart ? "NORTH" : $"AFTER WAVE {world.DepartureWave}", x, y + 16, 2, Gold);
        d.Panel(x - 79, y - 84, 158, 36, lit ? Gold : 0xbf854c);
        int slot = x - 63;
        foreach (var item in Siege.CaravanGoods)
        {
            int count = world.CaravanStock(item);
            Goods(item, slot, y - 66, 12);
            d.Label($"{count}/{Siege.CaravanLimit}", slot + 24, y - 73, 2,
                count == Siege.CaravanLimit ? Gold : Cream);
            slot += 52;
        }
    }

    private void DockSign(int x, int y, bool take, bool lit)
    {
        int dir = take ? -1 : 1;
        uint color = take ? 0xffc14au : 0x67caffu;
        d.Panel(x - 15, y - 16, 30, 32, lit ? color : 0xbf854c, take ? 0x632d12u : 0x15364bu);
        d.Line(x, y - dir * 8, x, y + dir * 7, 4, color);
        for (int side = -1; side <= 1; side += 2)
            d.Line(x + side * 7, y, x, y + dir * 7, 4, color);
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
            if (count == 0) Stamp(item, u, y - 16);
            else Stack(item, count, u, y - 19, pair ? 12 : 15);
            d.Label(count == 0 ? "!" : count.ToString(), u, y - 3, 2,
                count == 0 ? Red : count == capacity ? Gold : Cream);
        }
    }

    private void Stamp(Item item, int x, int y)
    {
        d.Opacity = .78f;
        Goods(item, x, y, 9);
        d.Opacity = 1;
    }

    private void Stack(Item item, int amount, int x, int y, int size)
    {
        if (amount >= 2) Goods(item, x - size / 2, y - 4, size);
        if (amount >= 4) Goods(item, x + size / 3, y - 12, size);
        Goods(item, x + (amount >= 2 ? size / 3 : 0), y, size);
    }

    private void Source(Item item, int x, int y)
    {
        switch (item)
        {
            case Item.Log:
                d.Sprite(docks, Stump, x, y - 4, 69, 48);
                Goods(item, x, y - 23, 18);
                break;
            case Item.Ore:
                d.Sprite(docks, Cart, x, y - 8, 76, 56);
                Stack(item, 4, x, y - 30, 16);
                break;
            case Item.Tar:
                d.Sprite(docks, Barrel, x, y - 9, 49, 57);
                d.Oval(x, y - 28, 14, 6, 0x4a1753);
                Goods(item, x, y - 16, 14);
                break;
        }
    }

    private void Workbench(Machine machine, int x, int y, bool near)
    {
        if (machine.Building.Damaged)
        {
            RepairMarker(machine.Building, x, y - 8);
            return;
        }
        Shadow(x, y, 27, 8);
        d.Sprite(docks, machine.Recipe.Product == Item.Iron ? Anvil : Stump, x, y - 11, 49, 36);
        if (machine.Recipe.Product == Item.Oil)
            d.Sprite(docks, Paddle, x, y - 23, 13, 44, angle: .81f);
        else d.Sprite(workshop, Hammer, x, y - 22, 32, 33);
        if (near || machine.Jammed > 0) d.Label("WORK", x, y - 5, 2, Gold);
    }

    private void Glint(int x, int y)
    {
        int size = 5 + Wave(3, 8);
        d.Line(x - size, y, x + size, y, 2, Cream);
        d.Line(x, y - size, x, y + size, 2, Cream);
    }
}
