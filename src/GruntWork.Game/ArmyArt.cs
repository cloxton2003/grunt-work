using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void March(Enemy enemy, int x, int y)
    {
        if (game.Settings.ReducedMotion || enemy.Attack > 0 || enemy.SpecialTicks > 0 || enemy.Distance >= 1) return;
        for (int i = 0; i < 3; i++)
        {
            int age = (time + Math.Abs(enemy.Lane) + i * 10) % 30;
            int size = 4 + age / 3;
            d.Opacity = .5f * (1 - age / 30f);
            d.Oval(x + (i - 1) * (age + 7), y - age / 2, size, size / 2, 0xecd1a8);
        }
        d.Opacity = 1;
    }

    private void Banner(int x, int y, int height)
    {
        int top = y - height;
        d.Rod(x, y, x, top, 4, Brass);
        d.Oval(x, top, 5, 5, Gold);
        int wave = Wave(3, 6);
        for (int i = 0; i < 4; i++)
        {
            int u = x + 1 + 7 * i;
            int v = top + 6 + wave * i / 3;
            d.Box(u, v, 8, 23 - i * 2, Black);
            d.Box(u, v + 2, 7, 19 - i * 2, Rust);
            d.Box(u, v + 3, 7, 2, Red);
        }
        d.Line(x + 6, top + 12, x + 13, top + 19, 3, Gold);
        d.Line(x + 13, top + 19, x + 20, top + 11, 3, Gold);
    }

    private void ArmorPips(int x, int y, int count)
    {
        for (int i = 0; i < count; i++)
        {
            int u = x + 5 * (2 * i - count + 1);
            d.Box(u - 5, y - 5, 10, 11, Black);
            d.Box(u - 3, y - 3, 6, 7, 0x8ac9f2);
            d.Box(u - 3, y - 3, 6, 2, Cream);
        }
    }

    private void WarDrum(int x, int y)
    {
        d.Box(x - 17, y - 10, 34, 21, Black);
        d.Box(x - 14, y - 8, 28, 17, Rust);
        for (int i = -1; i <= 1; i++)
        {
            d.Line(x + 9 * i - 4, y - 5, x + 9 * i, y + 8, 2, Gold);
            d.Line(x + 9 * i, y + 8, x + 9 * i + 4, y - 5, 2, Gold);
        }
        d.Oval(x, y - 8, 17, 8, Black);
        d.Oval(x, y - 8, 14, 5, Cream);
        d.Rod(x + 21, y - 23, x + 6, y - 13 + Wave(5, 3), 3, Brass);
    }

    private void Soldier(Enemy e, int x, int y)
    {
        Shadow(x, y, e.Heavy ? 34 : 25, 8);
        int step = e.Attack > 0 ? 0 : Wave(3, 5);
        int height = e.Type == Foe.Hound ? 45 : 60;
        float windup = Math.Min(1, e.Attack / (float)e.Windup);
        if (e.Type is Foe.Ogre or Foe.Giant)
        {
            bool giant = e.Type == Foe.Giant;
            height = giant ? 105 : 79;
            Orc(giant ? new(4, 4, 0, 1) : new(3, 1, 5, 3), x, y, giant ? 13 : 10, step, (int)(windup * 26));
            d.Sprite(tools, Mace, x + (giant ? 48 : 39), y - 38 - windup * 35, giant ? 72 : 52, giant ? 78 : 58);
        }
        else if (e.Type == Foe.Engine)
        {
            d.Sprite(workshop, Ram, x, y - 30, 82, 62);
            d.Rod(x - 26, y - 18, x + 24, y - 53, 5, Brass);
            Goods(Item.Ore, x + 24, y - 55, 12);
        }
        else
        {
            bool shield = e.Type == Foe.Shield && e.Plates > 0;
            var unit = e.Type == Foe.Hound ? Wolf : shield ? Guard : Knight;
            if (e.Type == Foe.Drummer || shield) Banner(x - 22, y - 7, 64);
            if (e.Type == Foe.Infantry) height = 70;
            d.Sprite(workshop, unit, x, y - height / 2 + step, e.Heavy ? 60 : 51, height, e.Lane > 0, step * .019f);
            switch (e.Type)
            {
                case Foe.Infantry when e.Plates > 0:
                    d.Rod(x - 17, y - 29, x + 17, y - 29, 14, Slate);
                    d.Line(x - 16, y - 33, x + 16, y - 33, 4, 0x97c7dc);
                    d.Oval(x, y - 27, 5, 5, Brass);
                    break;
                case Foe.Sapper: d.Sprite(tools, Pick, x + 19, y - 32, 30, 34); break;
                case Foe.Engineer: d.Sprite(workshop, Hammer, x + 19, y - 32, 36, 39, angle: Wave(5, 4) * .1f); break;
                case Foe.FireArcher:
                    d.Sprite(crew, new(1003, 930, 242, 324), x + 19, y - 23, 28, 40);
                    Flame(x + 24, y - 43, 11);
                    break;
                case Foe.Drummer:
                    WarDrum(x, y - 18);
                    if (game.World is { Road: null, RallyTicks: > 0 })
                    {
                        d.Line(x - 15, y - 6, x + 15, y - 32, 7, Black);
                        d.Line(x - 15, y - 6, x + 15, y - 32, 4, Red);
                    }
                    break;
            }
        }
        if (e.Plates > 0) ArmorPips(x, y - 3, e.Plates);
        if (e.Heavy) Meter(x, y - height, 54, e.Life / e.Max, Red, 5);
        if (windup > 0) Meter(x, y + 7, 48, windup, Gold, 6);
    }
}
