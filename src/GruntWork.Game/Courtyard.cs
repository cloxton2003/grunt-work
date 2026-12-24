using GruntWork.Core;
using Microsoft.Xna.Framework;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void DrawTerrain() =>
        d.Sprite(keep, keep.Bounds, 640, 360, 1280, 720);

    // Exclude the irregular gutters between painted props.
    private static readonly Rectangle Kettle = new(25, 0, 450, 249), Rack = new(492, 24, 450, 225),
        Bench = new(954, 18, 470, 232), TarVat = new(55, 281, 377, 248),
        Well = new(524, 253, 369, 292), Mine = new(961, 265, 448, 266),
        Logs = new(30, 587, 414, 207), Stage = new(446, 557, 510, 245),
        Forge = new(967, 534, 445, 270), Stump = new(53, 808, 370, 255),
        Boulder = new(493, 810, 380, 256), Plank = new(989, 898, 373, 83),
        Post = new(605, 350, 20, 72);

    private static readonly Rectangle Hammer = new(966, 636, 269, 293), Knight = new(16, 931, 279, 321),
        Guard = new(342, 935, 251, 316), Wolf = new(629, 964, 276, 285), Ram = new(909, 942, 345, 307);
    private static Rectangle Icon(Item item) => item switch
    {
        Item.Log => new(11, 363, 299, 252),
        Item.Ore => new(331, 352, 276, 262),
        Item.Iron => new(634, 368, 302, 238),
        Item.Arrows => new(945, 345, 309, 278),
        Item.Kit => Hammer,
        Item.Tar => new(381, 648, 172, 277),
        Item.Oil => new(640, 630, 274, 299),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    };

    private void Shadow(int x, int y, int width, int height)
    {
        float previous = d.Opacity;
        d.Opacity *= .32f;
        d.Oval(x + 4, y + 2, width, height, Black);
        d.Oval(x, y, width * 3 / 4, height * 2 / 3, Black);
        d.Opacity = previous;
    }

    private static readonly Rectangle Backpack = new(0, 12, 412, 396), Fist = new(461, 7, 336, 405),
        Boots = new(844, 10, 393, 392), Axe = new(20, 422, 399, 401), Pick = new(445, 422, 376, 401),
        Ladle = new(852, 427, 397, 394), Mace = new(26, 824, 384, 429), BattleAxe = new(429, 824, 403, 430),
        Fire = new(876, 824, 341, 430);

    private void Flame(int x, int y, int r) =>
        d.Sprite(tools, Fire, x, y, r * 2, r * 2.5f + Wave(3, 5));

    private void Goods(Item item, int x, int y, int size = 16)
    {
        if (item == Item.None) return;
        if (item == Item.Kit)
            d.Sprite(workshop, Icon(Item.Log), x - size * .24f, y + size * .25f, size * 2.2f, size * 1.8f);
        var source = Icon(item);
        float ratio = size * 2.6f / Math.Max(source.Width, source.Height);
        d.Sprite(workshop, source, x, y, source.Width * ratio, source.Height * ratio);
    }

    private void Meter(int x, int y, int width, float fraction, uint color, int height = 10)
    {
        d.Box(x - width / 2 - 2, y - 2, width + 4, height + 4, Black);
        d.Box(x - width / 2, y, width, height, 0x564f42);
        d.Box(x - width / 2, y, (int)(width * Math.Clamp(fraction, 0, 1)), height, color);
    }
}
