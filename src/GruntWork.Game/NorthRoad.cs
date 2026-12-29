using GruntWork.Core;
using Microsoft.Xna.Framework;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Rectangle Wagon = new(49, 13, 383, 399),
        Shield = new(932, 37, 270, 370),
        TreeTrunk = new(18, 457, 835, 329), Lookout = new(866, 422, 371, 403),
        Ravine = new(6, 828, 823, 386), Camp = new(830, 841, 416, 409);

    private void NorthRoad(Siege world, Expedition road)
    {
        // A continuous strip of terrain scrolls with distance, not time spent fighting.
        int height = 720 + Expedition.Scroll;
        float scroll = road.Progress * Expedition.Scroll;
        if (game.Settings.ReducedMotion) scroll = Expedition.Scroll / 2;
        d.Sprite(canyon, canyon.Bounds, 640, 720 - height / 2 + scroll, 1280, height, road.SecondLeg);
        RoadLandmarks(world, road);
        if (road.FallingRock is { } rock)
        {
            int shadow = (int)(12 + 29 * rock.Progress);
            Shadow((int)rock.Position.X, (int)rock.Position.Y, shadow, shadow);
            DrawIncoming(rock.Position, rock.Progress, rock: true, fromCliff: true);
        }
        foreach (var escort in road.Escorts) DrawEscort(escort, road);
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
        bool moving = road.Stop == RoadStop.None && !game.Settings.ReducedMotion;
        int bob = moving ? Wave(2, 5) : 0;
        if (moving)
        {
            for (int i = 0; i < 10; i++)
            {
                int age = (road.Elapsed + i * 7) % 36;
                int side = i % 2 == 0 ? -1 : 1;
                d.Opacity = .48f * (1 - age / 36f);
                d.Oval(x + side * (62 + age), y + 41 + age / 2, 7 + age / 2, 5 + age / 3, 0xffe1af);
            }
            d.Opacity = 1;
        }

        int nose = (int)road.Boar.Y;
        Shadow(x, nose + 16, 45, 49);
        for (int side = -1; side <= 1; side += 2)
            d.Rod(x + side * 47, y - 76, x + side * 29, nose, 5, 0xc18040);
        bool step = moving && road.Distance / 10 % 2 == 1;
        var pose = new Rectangle(step ? 1140 : 250, 58, 387, 772);
        d.Sprite(boar, pose, x, nose + bob, 88, 122);
        Shadow(x, y + 13, 92, 49);
        d.Sprite(caravan, Wagon, x, y - 21 + bob, 171, 163);
        foreach (var item in Siege.CaravanGoods)
        {
            int count = world.CaravanStock(item);
            if (count == 0) continue;
            var at = road.Supply(item);
            int slotX = (int)at.X + Math.Sign(x - (int)at.X) * 20, slotY = (int)at.Y + bob;
            int stack = item == Item.Arrows ? (count + 3) / 4 : count;
            for (int i = stack - 1; i >= 0; i--)
            {
                if (item == Item.Arrows)
                {
                    int dx = (2 * i - stack + 1) * 6;
                    d.Sprite(workshop, Icon(item), x + dx, slotY - 18, 52, 52, angle: dx * .009f - .65f);
                }
                else
                    Goods(item, slotX + (i % 2 == 0 ? -4 : 4), slotY + 13 - i * 7, 18);
            }
            if (road.CanTake(item)) Glint(slotX, slotY - (item == Item.Arrows ? 45 : 10 + stack * 7));
        }
        if (road.Integrity < 100 && world.Crew.Any(w => w.Cargo == Item.Kit))
            d.Label("REPAIR", x, y + 48, 2, Gold);
    }

    private void RoadLandmarks(Siege world, Expedition road)
    {
        int treeY = (int)road.Tree.Y;
        if (!road.SecondLeg && treeY is > -100 and < 800)
        {
            if (road.Distance <= Expedition.FirstStop)
            {
                Shadow(640, treeY + 32, 207, 23);
                d.Sprite(caravan, TreeTrunk, 625, treeY - 3, 460, 163);
                if (road.Stop == RoadStop.Tree)
                {
                    d.Panel(575, 100, 130, 41);
                    d.Sprite(tools, Axe, 605, 120, 30, 30);
                    d.Text($"{road.Work} / {road.WorkRequired}", 659, 109, 3, Gold);
                }
            }
            else
            {
                float split = game.Settings.ReducedMotion ? 1 : Smooth((treeY - 204) / 72f);
                d.Sprite(caravan, new(18, 457, 446, 329), 518 - 217 * split, treeY, 246, 163,
                    angle: -.32f * split);
                d.Sprite(caravan, new(464, 457, 389, 329), 748 + 217 * split, treeY, 214, 163,
                    angle: .38f * split);
            }
        }

        int campY = (int)road.Camp.Y, campX = (int)road.Camp.X;
        if (campY is > -30 and < 880)
        {
            Shadow(campX, campY, 83, 19);
            d.Sprite(caravan, Camp, campX, campY - 57, 168, 156, road.SecondLeg);
            if (road.CampInReach || road.Searched)
            {
                int labelX = campX + (road.SecondLeg ? 53 : -53);
                d.Panel(labelX - 54, campY - 164, 108, 33);
                d.Text(road.Searched ? "LOOTED" : "SEARCH", labelX, campY - 155, 2, Gold);
            }
        }

        int bridgeY = (int)road.Bridge.Y;
        if (bridgeY is < -10 or > 950) return;
        d.Sprite(caravan, Ravine, 640, bridgeY - 76, 826, 207);
        // Reuse the intact, riveted boards from the crossing for the new deck.
        for (int i = 0; i < road.Planks * 4; i++)
        {
            int y = bridgeY - 19 - i * 18;
            for (int lane = -1; lane <= 1; lane++)
                d.Sprite(caravan, new(375, 1133, 133, 39), 640 + lane * 165, y,
                    167, 22, (i + lane) % 2 == 0, i % 2 == 0 ? .016f : -.016f);
        }
        if (road.Stop != RoadStop.Bridge) return;
        d.Panel(578, 96, 124, 40);
        Goods(Item.Log, 606, 115, 14);
        d.Text($"{road.Planks} / {Expedition.BridgeCost}", 661, 105, 3, Gold);
        if (world.NeedsSalvage(road))
        {
            int x = (int)road.Salvage.X, y = (int)road.Salvage.Y;
            d.Sprite(stations, Logs, x, y - 24, 124, 61);
            d.Label("SALVAGE", x, y + 8, 2, Gold);
        }
    }

    private void DrawEscort(Escort escort, Expedition road)
    {
        int x = (int)escort.ArcherAt.X, y = (int)escort.ArcherAt.Y, side = escort.Side;
        if (escort.SniperLife > 0)
        {
            int ledgeX = (int)escort.Ledge.X, ledgeY = (int)escort.Ledge.Y;
            d.Sprite(caravan, Lookout, ledgeX, ledgeY - 26, 146, 159, side < 0);
            Meter(ledgeX, ledgeY - 110, 64, (float)escort.SniperLife / Escort.SniperStrength, Red, 7);
        }
        foreach (var raider in escort.Raiders)
        {
            int enemyX = (int)raider.Position.X, enemyY = (int)raider.Position.Y;
            var sprite = raider.Type switch { Foe.Hound => Wolf, Foe.Shield => Guard, _ => Knight };
            int height = raider.Type == Foe.Hound ? 46 : 64;
            Shadow(enemyX, enemyY, 25, 8);
            int step = Wave(3, 5);
            d.Sprite(workshop, sprite, enemyX, enemyY - height / 2 + step, 54, height, side > 0, step * .019f);
        }

        int march = road.Stop == RoadStop.None ? side * Wave(6, 5) : 0;
        int gx = (int)escort.GuardAt.X, gy = (int)escort.GuardAt.Y;
        Shadow(gx, gy, 35, 10);
        Orc(new Outfit(0, 0, 1, 1), gx, gy + (escort.Braced ? 6 : 0), 10,
            escort.Braced ? 0 : march, escort.Braced ? 22 : 6, side);
        if (escort.Shield > 0)
            d.Sprite(caravan, Shield, gx + side * 22, gy - (escort.Braced ? 35 : 23),
                escort.Braced ? 57 : 44, 58, side < 0, side * (escort.Braced ? -.08f : .24f));
        Meter(gx, gy + 12, 67, (float)escort.Shield / escort.MaxShield, Teal, 7);
        if (escort.NeedsRepair) Goods(Item.Log, gx + side * 46, gy + 13, 13);

        Shadow(x, y, 31, 10);
        Orc(Outfit.Default(side > 0 ? 1 : 0), x, y, 10, -march, 18, side);
        d.Sprite(crew, new(1003, 930, 242, 324), x + side * 26, y - 31, 42, 56, side > 0, side * .58f);
        d.Panel(x - 33, y + 7, 66, 33, escort.Ammo <= 2 ? Red : Brass);
        Goods(Item.Arrows, x - 12, y + 23, 12);
        d.Text(escort.Ammo.ToString(), x + 14, y + 11, 3, escort.Ammo <= 2 ? Red : Cream);
    }
}
