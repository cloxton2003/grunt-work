using GruntWork.Core;
using Microsoft.Xna.Framework;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Rectangle Wagon = new(54, 32, 576, 936),
        Palisade = new(692, 125, 756, 320), Wreckage = new(692, 660, 762, 282);

    private void NorthRoad(Siege world, Expedition road)
    {
        if (road.Assaulting)
        {
            DrawTerrain(world.Destination);
            foreach (var escort in road.Escorts)
            {
                var perch = Perch(world.Destination, escort.Side);
                d.Sprite(workshop, Guard, perch.X, perch.Y - 22, 62, 65, escort.Side > 0);
            }
            d.Sprite(workshop, Ram, 640, (int)Expedition.Ram.Y - 28, 118, 90);
            Goods(Item.Log, 640, (int)Expedition.Ram.Y + 18, 19);
        }
        else
        {
            // Overscan lets the cliff edges drift south without exposing the frame.
            float progress = game.Settings.ReducedMotion ? .5f : (float)road.Elapsed / Expedition.Duration;
            d.Sprite(canyon, canyon.Bounds, 640, 312 + progress * 96, 1452, 816);
        }

        foreach (var escort in road.Escorts) DrawEscort(escort, road.Assaulting);
        DrawWagon(world, road);
        foreach (var worker in world.Crew.OrderBy(w => w.Position.Y)) Grunt(world, worker);
        foreach (var worker in world.Crew) PlayerMarker(world, worker);
        d.End();
        d.Begin();
        DrawEffects();
        RoadOrders(world, road);
    }

    private void DrawWagon(Siege world, Expedition road)
    {
        int x = (int)road.Cart.X, y = (int)road.Cart.Y;
        int bob = road.Assaulting ? 0 : Wave(2, 5);
        if (!road.Assaulting && !game.Settings.ReducedMotion)
        {
            for (int i = 0; i < 10; i++)
            {
                int age = (road.Elapsed + i * 7) % 36;
                int side = i % 2 == 0 ? -1 : 1;
                d.Opacity = .48f * (1 - age / 36f);
                d.Oval(x + side * (50 + age), y + 45 + age / 2, 7 + age / 2, 5 + age / 3, 0xffe1af);
            }
            d.Opacity = 1;
        }
        Shadow(x + 6, y + 22, 70, 35);
        d.Sprite(caravan, Wagon, x, y - 35 + bob, 119, 193);
        int row = (int)road.Supply(Item.Arrows).Y;
        d.Panel(x - 156, row - 26, 312, 52);
        d.Box(x - 52, row - 15, 1, 30, Brass);
        d.Box(x + 52, row - 15, 1, 30, Brass);
        foreach (var item in Siege.CaravanGoods)
        {
            int slot = (int)road.Supply(item).X;
            int count = world.CaravanStock(item);
            bool available = road.CanTake(item) && count > 0;
            if (available)
                d.Box(slot - 33, row + 18, 66, 3, Gold);
            else
                d.Opacity = .55f;
            Goods(item, slot - 15, row, 17);
            d.Opacity = 1;
            uint color = available ? Cream : Muted;
            d.Text(count.ToString(), slot + 21, row - 12, 3, count == 0 ? Red : color);
        }
    }

    private void RoadOrders(Siege world, Expedition road)
    {
        d.Panel(30, 18, 202, 64);
        d.Text("CARAVAN", 131, 29, 3, Cream);
        Meter(131, 60, 166, road.Integrity / 100f, Red);
        d.Panel(510, 16, 260, 64);
        if (road.Assaulting)
        {
            d.Text($"TAKE {world.Destination}".ToUpperInvariant(), 640, 27, 3, Gold, max: 226);
            Meter(640, 57, 222, (float)road.EnemyGate / Expedition.GateStrength, Red);
            d.Label("ENEMY GATE", 640, 89, 2, Cream);
            int seconds = (road.CounterattackIn + Siege.TickRate - 1) / Siege.TickRate;
            d.Panel(1010, 17, 245, 67);
            d.Text($"INCOMING   {seconds}s", 1132, 38, 3, seconds <= 2 ? Red : Gold, max: 218);
        }
        else
        {
            int seconds = (Expedition.Duration - road.Elapsed + Siege.TickRate - 1) / Siege.TickRate;
            d.Text("NORTH ROAD", 604, 26, 3, Cream, max: 156);
            d.Text($"{seconds}S", 724, 26, 3);
            Meter(640, 57, 222, (float)road.Elapsed / Expedition.Duration, Gold);
        }

        d.Panel(28, 550, 204, 138);
        d.Text("FIELD ORDERS", 130, 562, 3, Cream, max: 168);
        d.Box(46, 595, 168, 1, Brass);
        d.Text(road.Assaulting ? "BREAK THE GATE" : "STOP ON SUPPLIES", 130, 605, 2, max: 174);
        d.Text("ARROWS TO ARCHERS", 130, 631, 2, max: 174);
        d.Text(road.Assaulting ? "LOGS TO RAM" : "LOG / KIT TO WALL", 130, 657, 2, max: 174);
        if (world.Crew.Any(w => w.Count > 0 && System.Numerics.Vector2.Distance(w.Position, road.Cart) <= 50))
            ConfirmPrompt("STOW", 1090, 592);
    }

    private void DrawEscort(Escort escort, bool assaulting)
    {
        int x = (int)escort.ArcherAt.X, y = (int)escort.ArcherAt.Y;
        int side = escort.Side;
        if (escort.RaiderLife > 0)
        {
            int enemyY = (int)escort.Raider.Y;
            Shadow(x, enemyY, 27, 9);
            int step = Wave(3, 5);
            d.Sprite(workshop, Knight, x, enemyY - 32 + step, 60, 69, side > 0, step * .019f);
        }
        if (!assaulting) DrawBarricade(escort);
        Shadow(x, y, 31, 10);
        Orc(Outfit.Default(side > 0 ? 1 : 0), x, y, 10, assaulting ? 0 : Wave(3, 6), 18, -side);
        d.Sprite(crew, new(1003, 930, 242, 324), x - side * 26, y - 31, 42, 56, side < 0, -side * .58f);
        int badge = x + side * 48;
        d.Panel(badge - 36, y + 6, 72, 34, escort.Ammo <= 2 ? Red : Brass);
        Goods(Item.Arrows, badge - 12, y + 23, 13);
        d.Text(escort.Ammo.ToString(), badge + 15, y + 11, 3, escort.Ammo <= 2 ? Red : Cream);
    }

    private void DrawBarricade(Escort escort)
    {
        int x = (int)escort.Carrier.X, y = (int)escort.Carrier.Y;
        int side = escort.Side;
        int carrier = x + side * 59;
        Shadow(carrier, y - 30, 26, 9);
        Orc(Outfit.Default(3), carrier, y - 31, 9, Wave(3, 6), face: -side);
        bool broken = escort.Deployed && escort.Barricade == 0;
        Shadow(x, y, 95, 14);
        d.Sprite(caravan, broken ? Wreckage : Palisade, x, y - 28, 182, broken ? 66 : 76, side > 0);
        if (!escort.Deployed) return;
        Meter(x, y - 6, 86, (float)escort.Barricade / Escort.WallStrength, Gold, 8);
        if (escort.Barricade < Escort.WallStrength) Goods(Item.Log, x + side * 68, y - 6, 16);

        if (escort.Roadside is not (RoadsideDefense.Broken or RoadsideDefense.Ready)) return;
        int extension = (int)escort.RoadsideAt.X;
        bool ready = escort.Roadside == RoadsideDefense.Ready;
        Shadow(extension, y, 57, 10);
        d.Sprite(caravan, ready ? Palisade : Wreckage, extension, y - 17, 112, ready ? 48 : 41, side > 0);
        d.Panel(extension - 63, y - 72, 126, 32, ready ? Teal : Gold);
        if (!ready) Goods(Item.Log, extension - 41, y - 56, 12);
        d.Text(ready ? "GUARDED" : "+1 BLOCK", extension + (ready ? 0 : 15), y - 64, 2,
            ready ? Teal : Cream, max: 76);
    }
}
