using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void Districts(Siege world)
    {
        // Keep the paving visible through the roads; curbs are not obstacles.
        Crossing(450);
        Crossing(830);
        Road(282, 186, 1094, 0x9b3825);
        Road(493, 74, 1206, 0x88683f);
        foreach (var machine in world.Machines)
        {
            var r = machine.Recipe;
            if (!world.HasCaravan && r.Wave > world.Wave) continue;
            uint trim = r.Product is Item.Iron or Item.Oil ? 0x734585u : 0x266691u;
            Platform(r.X, r.Y, 132, trim);
            Pennant(r.X - 144 * r.Side, r.Y - 16, trim, r.Product);
            // Each workshop stages its own finished supplies, without a warehouse round trip.
            d.Box(r.X + 79 * r.Side - 39, r.Y + 28, 78, 6, Gold);
            if (world.Clock < 0 && !machine.Building.Damaged)
            {
                string name = r.Product switch
                {
                    Item.Iron => "FORGE", Item.Arrows => "ARROW RACK",
                    Item.Kit => "REPAIR BENCH", _ => "OIL KETTLE"
                };
                d.Panel(r.X - 66, r.Y - 99, 132, 29, trim);
                d.Text(name, r.X, r.Y - 91, 2, Cream, max: 114);
            }
        }
        foreach (var pad in world.Pads)
        {
            if (pad.Job != Job.Gather || !world.Active(pad)) continue;
            int x = (int)pad.At.X, y = (int)pad.At.Y;
            const int radius = Siege.GatherRadius;
            d.Oval(x, y, radius, radius, Black);
            d.Oval(x, y, radius - 2, radius - 2, Gold);
            d.Oval(x, y, radius - 5, radius - 5, 0x51602b);
            Pennant(x + (x < 640 ? -53 : 53), y - 4, 0x52772c, pad.Item);
        }
    }

    private void Crossing(int x)
    {
        d.Opacity = .18f;
        d.Box(x - 24, 305, 48, 165, 0x55391d);
        d.Opacity = .42f;
        for (int y = 313; y < 468; y += 26)
            for (int side = -1; side <= 1; side += 2)
            {
                d.Box(x + side * 24 - 3, y, 6, 25, 0x68452e);
                d.Box(x + side * 24 - 3, y, 1, 24, Cream);
            }
        d.Opacity = 1;
    }

    private void Road(int y, int left, int right, uint edging)
    {
        d.Opacity = .22f;
        d.Box(left, y - 23, right - left, 46, 0x55391d);
        for (int side = -1; side <= 1; side += 2)
        {
            int top = y + side * 23;
            for (int x = left; x < right - 24; x += 32)
            {
                d.Opacity = .48f;
                d.Box(x, top, 31, 6, 0x513a28);
                d.Box(x + 1, top, 29, 4, edging);
                d.Box(x + 2, top, 28, 1, Cream);
            }
        }
        d.Opacity = 1;
    }

    private void Platform(int x, int y, int halfWidth, uint trim)
    {
        int left = x - halfWidth, width = halfWidth * 2;
        Shadow(x, y + 26, halfWidth + 12, 17);
        d.Opacity = .82f;
        d.Box(left, y - 32, width, 69, 0x422716);
        for (int i = 0; i < 6; i++)
        {
            int row = y - 30 + i * 10;
            d.Box(left + 2, row, width - 4, 9, i % 2 == 0 ? 0x9f6738u : 0xb5814au);
            d.Box(left + 3, row, width - 6, 1, 0xf8cb84);
            d.Box(left + width / 3 + i * 47 % (width / 2), row, 2, 9, 0x5a3823);
        }
        d.Opacity = 1;
        d.Box(left + 2, y + 28, width - 4, 7, trim);
        for (int side = -1; side <= 1; side += 2)
        {
            int post = x + side * (halfWidth - 7);
            d.Box(post - 5, y - 32, 10, 69, Black);
            d.Box(post - 4, y - 31, 8, 66, trim);
            d.Oval(post, y - 26, 3, 3, Gold);
            d.Oval(post, y + 30, 3, 3, Gold);
        }
    }

    private void Pennant(int x, int y, uint trim, Item item)
    {
        d.Rod(x, y, x, y - 69, 5, 0x50311a);
        d.Rod(x - 20, y - 65, x + 20, y - 65, 5, 0x493222);
        d.Box(x - 17, y - 63, 34, 39, Black);
        d.Box(x - 15, y - 63, 30, 37, trim);
        for (int i = 0; i < 9; i++) d.Box(x - 15 + i * 2, y - 26 + i, 30 - i * 4, 1, trim);
        Goods(item, x, y - 44, 12);
        d.Oval(x, y - 71, 4, 4, Gold);
    }
}
