using System.Numerics;
using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void DrawBombardment(Siege world)
    {
        foreach (var tower in world.Towers)
            Damage(tower.Building, 640 + tower.Side * 290, 68);
        foreach (var machine in world.Machines)
            Damage(machine.Building, machine.Recipe.X, machine.Recipe.Y - 91);

        if (world.Incoming is not { } shot) return;
        bool rock = shot.Kind == Missile.Boulder;
        float t = (world.Clock - shot.Launch) / (float)shot.Flight;
        var destination = shot.Target.Position;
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
        var from = new Vector2(x < 640 ? 760 : 520, 24);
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

    private void Damage(Building building, int x, int y)
    {
        if (!building.Damaged) return;
        int dockX = (int)building.Position.X, dockY = (int)building.Position.Y;
        Flame(x + 29, y + 47, building.Disabled ? 19 : 13);
        d.Panel(x - 58, y - 13, 116, 36, Red);
        d.Text(building.Disabled ? "OFFLINE" : "DAMAGED", x, y - 7, 2, Cream);
        Meter(x, y + 10, 92, (float)building.Integrity / Building.Full, Teal, 6);
        d.Panel(dockX - 53, dockY + 20, 106, 32, Gold);
        d.Sprite(workshop, Hammer, dockX - 34, dockY + 35, 25, 26);
        d.Text("REPAIR", dockX + 12, dockY + 29, 2, Gold);
    }
}
