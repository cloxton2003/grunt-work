using System.Numerics;
using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void DrawBombardment(Siege world)
    {
        if (world.Incoming is not { } shot) return;
        bool rock = shot.Kind == Missile.Boulder;
        float t = (world.Clock - shot.Launch) / (float)shot.Flight;
        Vector2? origin = shot.Origin is Vector2 feet ? Battlefield(world.Map, feet) - new Vector2(0, 26) : null;
        DrawIncoming(shot.Target.Position, t, rock, origin: origin);
    }

    private void DrawIncoming(Vector2 destination, float t, bool rock, bool fromCliff = false, Vector2? origin = null)
    {
        int x = (int)destination.X, y = (int)destination.Y;
        int radius = rock ? Siege.BlastRadius : 46;
        d.Opacity = .24f;
        d.Oval(x, y, radius, radius, Red);
        d.Opacity = 1;
        for (int i = 0; i < 24; i++)
        {
            float angle = MathF.Tau * i / 24;
            int u = x + (int)(MathF.Cos(angle) * radius);
            int v = y + (int)(MathF.Sin(angle) * radius);
            d.Oval(u, v, 5, 5, Black);
            d.Oval(u, v, 4, 4, Red);
        }
        d.Label("!", x, y - 24 + Wave(3, 5), 6, Gold);
        Meter(x, y + 22, 62, 1 - t, Red, 6);
        if (game.Settings.ReducedMotion) return;
        var from = origin ?? (fromCliff
            ? new Vector2(x < 640 ? 154 : 1126, 183)
            : new Vector2(x < 640 ? 760 : 520, 24));
        var point = Vector2.Lerp(from, destination, t);
        point.Y -= 4 * t * (1 - t) * (rock ? 116 : 45);
        int px = (int)point.X, py = (int)point.Y;
        if (rock)
        {
            d.Oval(px, py, 20, 19, Black);
            d.Oval(px, py - 1, 17, 16, Slate);
            d.Oval(px - 4, py - 7, 10, 6, Muted);
            d.Oval(px + 7, py + 6, 6, 5, Black);
        }
        else
        {
            var tail = Vector2.Normalize(from - destination) * 40;
            for (int i = -1; i <= 1; i++)
            {
                int u = px + i * 12, v = py - Math.Abs(i) * 12;
                d.Line(u, v, u + (int)tail.X, v + (int)tail.Y, 6, Black);
                d.Line(u, v, u + (int)tail.X, v + (int)tail.Y, 3, Red);
                d.Oval(u, v, 4, 4, Cream);
            }
        }
    }

    // Draw in the structure's own layer so runners and their cargo stay in front.
    private void FireDamage(Building building, int x, int y)
    {
        if (!building.Burning) return;
        int clock = game.Settings.ReducedMotion ? 0 : time;
        float severity = 1 - (float)building.Integrity / Building.Full;
        int size = 4 + (int)(severity * 16);
        int count = (int)Math.Ceiling(severity * 3);
        for (int i = 0; i < count; i++)
        {
            int u = x + (i == 0 ? 32 : i == 1 ? -30 : 2);
            int v = y - (i == 0 ? 0 : i == 1 ? 9 : 28);
            int phase = clock + x + i * 19;
            d.Opacity = .62f;
            d.Oval(u, v, size + 5, size, 0x281915);
            d.Rod(u - 9, v + 3, u + 4, v + 12, 2, 0x58321e);
            d.Line(u + 4, v + 12, u + 11, v + 6, 3, Black);
            for (int puff = 0; puff < 5; puff++)
            {
                int age = (phase + puff * 12) % 60;
                int radius = size / 2 + age / 5;
                d.Opacity = .66f * (1 - age / 60f);
                d.Oval(u + age / 4 + Wave(3, 7 + i), v - size - age, radius, radius,
                    puff % 2 == 0 ? 0x312622u : 0x524740u);
            }
            d.Opacity = .22f;
            d.Oval(u, v - size / 2, size * 2, size * 2, 0xff630b);
            d.Opacity = 1;
            Flame(u, v - size / 2, size + Wave(2, 4 + i));
            for (int spark = 0; spark < 4; spark++)
            {
                int age = (phase + spark * 9) % 36;
                int sx = u - 11 + spark * 7 + age / 5;
                int sy = v - size - age;
                d.Line(sx, sy, sx + 1, sy - 3, 2, spark % 2 == 0 ? Gold : Red);
            }
        }
    }

    private void WaterPail(int x, int y)
    {
        d.Oval(x, y - 3, 9, 10, Black);
        d.Oval(x, y - 3, 7, 8, Brass);
        d.Box(x - 10, y - 5, 20, 15, Black);
        d.Box(x - 8, y - 4, 16, 12, 0x975126);
        d.Box(x - 8, y + 4, 16, 2, Brass);
        d.Oval(x, y - 5, 11, 5, Cream);
        d.Oval(x, y - 5, 10, 4, 0x37caff);
        d.Oval(x - 3, y - 6, 4, 1, Cream);
    }

    private void WaterSplash(Effect fx, int age)
    {
        const int flight = 8;
        if (fx.Sound == Sound.Splash)
        {
            for (int i = 0; i < 6; i++)
            {
                float t = (age - i) / (float)flight;
                if (t < 0 || t > 1) continue;
                var p = Vector2.Lerp(fx.Position, fx.Target, t);
                p.Y -= 138 * t * (1 - t);
                d.Oval((int)p.X, (int)p.Y, 8 - i, 6 - i, 0x34bfff);
                d.Oval((int)p.X, (int)p.Y - 2, 3, 2, Cream);
            }
            age -= flight;
            if (age < 0) return;
        }
        int x = (int)fx.Target.X, y = (int)fx.Target.Y;
        d.Opacity = Math.Max(0, 1 - age / 21f);
        for (int i = -3; i <= 3; i++)
        {
            int rise = age * (5 - Math.Abs(i)) - age * age / 5;
            d.Oval(x + i * age, y - rise, 4, 5, i % 2 == 0 ? 0x61daffu : Cream);
            if (i % 2 == 0)
                d.Oval(x + i * 9 + age / 2, y - age * 2 + i * 4, 6 + age / 2, 6 + age / 2, 0xdaf5fa);
        }
        d.Opacity = 1;
    }

    private void KitMarker(int x, int y)
    {
        d.Oval(x, y, 18, 18, Black);
        d.Oval(x, y, 16, 16, Rust);
        Goods(Item.Kit, x, y, 13);
    }

    private void FireMarker(Building building, int x, int y)
    {
        d.Oval(x, y, 16, 16, Black);
        d.Oval(x, y, 14, 14, building.Disabled ? Rust : Slate);
        WaterPail(x, y);
        Meter(x, y + 16, 46, (float)building.Integrity / Building.Full, Teal, 4);
    }
}
