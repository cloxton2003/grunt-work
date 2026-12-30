using System.Numerics;
using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Microsoft.Xna.Framework.Rectangle CatapultBase = new(200, 8, 1120, 716),
        CatapultArm = new(200, 752, 1120, 256);
    private const float ReleaseAngle = 1.96f;

    // Offsets from the brass hinge in the painted arm, mirrored for the opposite wall.
    private static Vector2 ArmPoint(int outward, float angle, float along, float above)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return new(outward * (7 + along * cos - above * sin), -72 - along * sin - above * cos);
    }

    private static Vector2 CupOffset(int outward, float angle) => ArmPoint(outward, angle, 79, 11);

    private void DrawCatapult(Siege world, int x, int y, bool near)
    {
        int outward = -world.Catapult.Inward;
        bool flip = outward < 0;
        float recoil = game.Settings.ReducedMotion ? 0 : world.FlightTicks / (float)Siege.StoneFlight;
        float angle = float.Lerp(.12f, ReleaseAngle, recoil);
        var arm = ArmPoint(outward, angle, 43, 5);
        var cup = CupOffset(outward, angle);
        int sign = x + outward * 5;
        Shadow(x, y + 2, 87, 13);
        d.Panel(sign - 44, y + 2, 88, 37, near ? Teal : Brass, 0x382521);
        d.Sprite(catapult, CatapultBase, x, y - 39, 176, 94, flip);
        d.Sprite(catapult, CatapultArm, x + arm.X, y + arm.Y, 108, 34, flip, -outward * angle);
        if (world.Stones > 0 && recoil == 0)
            Goods(Item.Ore, x + (int)cup.X, y + (int)cup.Y - 6, 12);
        if (near) Glint(x + (int)cup.X, y + (int)cup.Y - 18);

        d.SignText("CATAPULT", sign, y - 8, 90);
        Goods(Item.Ore, sign - 20, y + 22, 10);
        d.Text($"{world.Stones}/{Siege.StoneCapacity}", sign + 14, y + 14, 2, world.Stones == 0 ? Red : Cream);
        if (world.ReloadTicks > 0)
            Meter(sign, y + 39, 78, 1 - world.ReloadTicks / (float)Siege.Reload, Teal, 5);
    }

    private void DrawStone(Siege world)
    {
        if (world.StoneTarget is not Enemy target) return;
        var end = Battlefield(world.Map, target.Position) - new Vector2(0, 16);
        int x = (int)end.X, y = (int)end.Y;
        for (int side = -1; side <= 1; side += 2)
            d.Rod(x + side * 24, y, x + side * 15, y, 4, Gold);
        if (game.Settings.ReducedMotion) return;
        var start = world.Catapult.At + YardScale * CupOffset(-world.Catapult.Inward, ReleaseAngle);
        float t = 1 - world.FlightTicks / (float)Siege.StoneFlight;
        for (int i = 4; i >= 0; i--)
        {
            float u = Math.Max(0, t - i * .024f);
            var p = Vector2.Lerp(start, end, u);
            p.Y -= 4 * u * (1 - u) * 78;
            if (i == 0) Goods(Item.Ore, (int)p.X, (int)p.Y, 16);
            else
            {
                d.Opacity = .72f - .14f * i;
                d.Oval((int)p.X, (int)p.Y, 14 - i * 2, 10 - i, Cream);
                d.Opacity = 1;
            }
        }
    }

    private void BattleOrders(Siege world)
    {
        if (world.Clock < 0 || world.Regrouping)
        {
            d.Panel(436, 678, 408, 38);
            d.Text(world.Clock < 0 ? world.Plan.Advice : "REGROUP / RESTOCK NOW", 640, 687, 3, Teal, max: 376);
        }
        else if (world.ReactionTicks > 0)
        {
            d.Panel(396, 673, 488, 43);
            d.Sprite(outfits, Costumes.Head(world.Crew[0].Seat.Look.Skin), 421, 693, 39, 35);
            d.Text(world.Reaction, 656, 685, 3, Gold, max: 420);
        }
    }
}
