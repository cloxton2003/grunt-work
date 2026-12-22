using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void NorthRoad(Siege world, Expedition road)
    {
        // Scroll the open paving, leaving the fortress wall behind.
        int scroll = game.Settings.ReducedMotion ? 90 : road.Elapsed * 180 / Expedition.Duration;
        d.Sprite(terrain, new(0, 338, terrain.Width, terrain.Height - 338), 640, 270 + scroll, 1600, 900);
        foreach (var escort in road.Escorts) DrawEscort(escort);

        int cartY = (int)road.Cart.Y;
        Shadow(640, cartY, 66, 16);
        d.Sprite(docks, Cart, 640, cartY - 28, 134, 99);
        foreach (var item in Siege.CaravanGoods)
        {
            var at = road.Supply(item);
            int x = (int)at.X, y = (int)at.Y;
            int count = world.CaravanStock(item);
            d.Panel(x - 45, y - 26, 90, 52, count > 0 ? Gold : Muted);
            Goods(item, x - 16, y, 19);
            d.Text(count.ToString(), x + 21, y - 11, 3, count > 0 ? Cream : Red);
        }
        foreach (var worker in world.Crew.OrderBy(w => w.Position.Y)) Grunt(world, worker);
        foreach (var worker in world.Crew) PlayerMarker(world, worker);
        d.End();
        d.Begin();
        DrawEffects();
        d.Panel(24, 17, 245, 78);
        d.Text("CARAVAN", 146, 30, 3, Gold);
        Meter(146, 72, 195, road.Integrity / 100f, Red);
        d.Panel(490, 17, 300, 67);
        d.Text($"NORTH ROAD   {(Expedition.Duration - road.Elapsed + Siege.TickRate - 1) / Siege.TickRate}s",
            640, 30, 3, Cream, max: 268);
        Meter(640, 65, 255, (float)road.Elapsed / Expedition.Duration, Gold);
        d.Panel(25, 506, 245, 148);
        d.Text("FIELD ORDERS", 147, 522, 3, Gold);
        d.Text("STOP ON SUPPLIES", 147, 560, 2);
        d.Text("ARROWS TO ARCHERS", 147, 590, 2);
        d.Text("LOG / KIT TO WALL", 147, 620, 2);
        if (world.Crew.Any(w => w.Count > 0 && System.Numerics.Vector2.Distance(w.Position, road.Cart) <= 50))
            ConfirmPrompt("STOW", 1090, 592);
    }

    private void DrawEscort(Escort escort)
    {
        int x = (int)escort.ArcherAt.X, y = (int)escort.ArcherAt.Y;
        int side = escort.Side;
        if (escort.RaiderLife > 0)
        {
            int enemyY = (int)escort.Raider.Y;
            Shadow(x, enemyY, 27, 9);
            d.Sprite(workshop, Knight, x, enemyY - 29, 58, 67);
        }
        int carrierX = (int)escort.Carrier.X + side * 68, wallY = (int)escort.Carrier.Y;
        Orc(Outfit.Default(3), carrierX, wallY + 16, 8, escort.Deployed ? 0 : Wave(4, 5));
        int wallX = (int)escort.Carrier.X;
        if (!escort.Deployed || escort.Barricade > 0)
        {
            for (int i = -2; i <= 2; i++)
                d.Rod(wallX + i * 21, wallY - 30, wallX + i * 21, wallY + 7, 14, 0x874822);
            d.Rod(wallX - 55, wallY - 5, wallX + 55, wallY - 21, 9, 0xd39348);
        }
        if (escort.Deployed)
        {
            Meter(x, wallY + 14, 100, escort.Barricade / 40f, Gold);
            if (escort.Barricade < 40) Goods(Item.Log, x - side * 70, wallY, 18);
        }
        Shadow(x, y, 31, 10);
        Orc(Outfit.Default(side > 0 ? 1 : 0), x, y, 9, 0, 18, -side);
        d.Sprite(crew, new(1003, 930, 242, 324), x - side * 26, y - 31, 42, 56, side < 0, -side * .58f);
        Goods(Item.Arrows, x - 26, y + 25, 15);
        d.Label(escort.Ammo.ToString(), x + 15, y + 16, 3, escort.Ammo <= 2 ? Red : Cream);
    }
}
