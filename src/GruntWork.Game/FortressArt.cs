using System.Numerics;
using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    // The northern paintings include the buildings, but never moving actors, stock or signs.
    private void DrawTerrain(Keep map)
    {
        var scene = map switch
        {
            Keep.Frostfang => frostfang,
            Keep.Bogkeep => bogkeep,
            _ => keep
        };
        d.Scene(scene);
        if (game.Settings.ReducedMotion) return;
        if (map == Keep.Frostfang)
        {
            for (int i = 0; i < 94; i++)
            {
                int x = (i * 293 + time / 3 + Wave(18, 37 + i % 17)) % 1280;
                int y = (i * 137 + time * (3 + i % 5) / 4) % 720;
                d.Opacity = .35f + .12f * (i % 4);
                int size = i % 5 == 0 ? 2 : 1;
                d.Oval(x, y, size, size, 0xffffff);
            }
        }
        else if (map == Keep.Bogkeep)
        {
            // Fireflies stay near the water and away from the workshop counters.
            for (int i = 0; i < 26; i++)
            {
                int inset = 20 + i * 47 % 160 + Wave(12, 24 + i);
                int x = i % 2 == 0 ? inset : 1280 - inset;
                int y = 68 + i * 149 % 575 + Wave(9, 34 + i);
                float glow = .5f + .45f * MathF.Sin(i * 7 + time / 26f);
                d.Opacity = glow * .22f;
                d.Oval(x, y, 6, 6, 0xdfff79);
                d.Opacity = glow;
                d.Oval(x, y, 2, 2, 0xfff693);
            }
        }
        d.Opacity = 1;
    }

    // Archer feet on the balcony, distinct from the ground-level delivery pad.
    private static (int X, int Y) Perch(Keep map, int side) => map switch
    {
        Keep.Frostfang => (640 + side * 311, 141),
        Keep.Bogkeep => side < 0 ? (333, 156) : (963, 161),
        _ => (640 + side * 290, 158)
    };

    // Project both enemies and their hit effects along the painted approach.
    // The swamp causeway runs diagonally in from the right of the gate.
    private static Vector2 Battlefield(Keep map, Vector2 feet)
    {
        float lane = feet.X - 640;
        float depth = Math.Clamp((feet.Y - 89) / 103, 0, 1);
        return map switch
        {
            Keep.Bogkeep => new(640 + 68 * (1 - depth) + lane * (.33f + .41f * depth), 66 + 86 * depth),
            Keep.Frostfang => new(640 + lane * (.45f + .36f * depth), 66 + 74 * depth),
            _ => new(640 + lane * .67f, feet.Y - Math.Max(0, feet.Y - 105) * .48f)
        };
    }

    private void Footsteps(Siege world, Worker worker, int x, int y)
    {
        var move = worker.Motion;
        if (game.Settings.ReducedMotion || move.LengthSquared() <= .1f) return;
        bool hazard = world.OnHazard(worker.Position);
        bool snow = world.Road == null && world.Map == Keep.Frostfang;
        for (int i = 0; i < 3; i++)
        {
            int age = (time + i * 6) % 18;
            int u = x - (int)(age * 3 * move.X), v = y - (int)(age * 3 * move.Y);
            d.Opacity = .47f - age * .025f;
            if (!hazard)
                d.Oval(u, v - age / 2, 3 + age / 4, 2 + age / 6, snow ? 0xe0efffu : 0xc3925cu);
            else if (snow)
                d.Line(u, v, u - (int)(22 * move.X), v - (int)(22 * move.Y), 3, 0xe3fbff);
            else
            {
                int side = i % 2 == 0 ? 1 : -1;
                int splash = age * (18 - age) / 4;
                d.Oval(u + side * (18 + age), v - splash, 5, 4, 0x452616);
                d.Oval(u + side * (22 + age), v - splash - 5, 3, 2, 0xa8744d);
            }
        }
        d.Opacity = 1;
    }
}
