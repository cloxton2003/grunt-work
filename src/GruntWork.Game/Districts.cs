using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void DrawWell(Siege world)
    {
        int x = (int)world.Well.X, y = (int)world.Well.Y;
        d.YardAnchor(x, y, StationScale);
        if (world.Map == Keep.Mudwall) d.Sprite(stations, Well, x, y - 32, 160, 125);
        int crest = StationPlate(x, y + 12, "WELL", 112, cloth: 0x176993);
        WaterPail(crest, y + 12);
    }

    private const int BadgeSpacing = 96;

    private void StationSign(Machine machine, string name, int width)
    {
        var recipe = machine.Recipe;
        int x = recipe.X, y = recipe.Y;
        // The crest points out the pickup side, including in mirrored courtyards.
        int crest = StationPlate(x, y + 4, name, width, recipe.Side);
        Goods(recipe.Product, crest, y + 4, 12);

        bool pair = recipe.Second != Item.None;
        Ingredient(recipe.First, pair ? x - BadgeSpacing / 2 : x);
        if (pair) Ingredient(recipe.Second, x + BadgeSpacing / 2);

        void Ingredient(Item item, int center)
        {
            // Each listed ingredient costs one unit per batch, regardless of output yield.
            ResourceBadge(center, y + 37, item, machine.Stock[(int)item], 1);
        }
    }

    private void ResourceBadge(int x, int y, Item item, int stock, int target, uint? color = null)
    {
        const int radius = 19, end = BadgeSpacing / 2 - radius;
        Capsule(y + 1, radius + 1, 0x28160f);
        Capsule(y, radius - 1, 0x9e582b);
        Capsule(y - 1, radius - 2, 0xe7a250);
        Capsule(y, radius - 4, 0x321f17);
        Capsule(y + 2, radius - 6, 0x412a1c);

        Goods(item, x - end + 6, y, 12);
        uint tint = color ?? (stock > 0 ? 0xc0eb59u : Red);
        d.Text($"{stock}/{target}", x + 16, y - 11, 3, tint, max: BadgeSpacing - 50);

        void Capsule(int center, int r, uint tint)
        {
            d.Box(x - end, center - r, end * 2, r * 2, tint);
            d.Oval(x - end, center, r, r, tint);
            d.Oval(x + end, center, r, r, tint);
        }
    }

    private void SourcePlate(int x, int y, string name, Item item, int width)
    {
        d.Sprite(stations, FramedPlank, x, y, width, 40);
        Goods(item, x - width / 2 + 29, y, 13);
        d.SignText(name, x + 17, y, width - 63, 17);
    }

    // Return the centre of the cloth so callers can use either an item or a station emblem.
    private int StationPlate(int x, int y, string name, int width, int side = -1, uint cloth = 0xa7281d)
    {
        d.Sprite(stations, FramedPlank, x, y, width, 39);
        d.SignText(name, x - side * 15, y, width - 61, 17);

        int crest = x + side * (width / 2 - 19);
        Banner(20, 0x32190e);
        Banner(18, 0xe9a451);
        Banner(16, cloth);
        d.Rod(crest - 20, y - 19, crest + 20, y - 19, 3, 0xd98a38);
        d.Oval(crest - 17, y - 19, 3, 3, Gold);
        d.Oval(crest + 17, y - 19, 3, 3, Gold);
        return crest;

        void Banner(int half, uint color)
        {
            d.Box(crest - half, y - 18, half * 2, 14 + half, color);
            for (int i = 0; i < half; i += 2)
                d.Box(crest - half + i, y - 4 + half + i / 2, 2 * (half - i), 1, color);
        }
    }

    private void Nameplate(int x, int y, string name, int width)
    {
        d.Sprite(stations, FramedPlank, x, y, width, 31);
        d.SignText(name, x, y, width - 24, 14);
    }

    private void StationMeter(int x, int y, float progress, uint color)
    {
        const int width = 88;
        int left = x - width / 2;
        Track(width, 6, 0x32190e);
        Track(width, 5, 0xc19457);
        Track(width, 4, 0x34281a);
        Track((int)(width * Math.Clamp(progress, 0, 1)), 3, color);

        void Track(int length, int radius, uint tint)
        {
            if (length == 0) return;
            d.Box(left, y - radius, length, radius * 2, tint);
            d.Oval(left, y, radius, radius, tint);
            d.Oval(left + length, y, radius, radius, tint);
        }
    }
}
