using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void DrawWell(Siege world)
    {
        int x = (int)world.Well.X, y = (int)world.Well.Y;
        d.YardAnchor(x, y, StationScale);
        if (world.Map == Keep.Mudwall)
        {
            d.Sprite(stations, Well, x, y - 32, 160, 125);
            Nameplate(x, y - 43, "WELL", 60);
        }
        else StandingSign(x + 96, y - 7, "WELL", 60);
    }

    private void StationSign(Keep map, Recipe recipe)
    {
        int x = recipe.X, y = recipe.Y;
        if (recipe.Product == Item.Iron)
        {
            if (map == Keep.Bogkeep)
            {
                StandingSign(x - 140, y - 34, "FORGE", 75);
                return;
            }
            // Suspend the board over the anvil, clear of the chimney.
            d.Sprite(stations, Post, x - 78, y - 69, 8, 54);
            d.Rod(x - 82, y - 94, x - 5, y - 94, 4, 0x925428);
            for (int i = 0; i < 2; i++)
            {
                int hook = x - 64 + i * 46;
                d.Line(hook, y - 94, hook, y - 80, 3, Black);
            }
            Nameplate(x - 41, y - 74, "FORGE", 66);
            return;
        }

        var (name, width) = recipe.Product switch
        {
            Item.Arrows => ("ARROW RACK", 104),
            Item.Kit => ("REPAIR BENCH", 118),
            Item.Oil => ("OIL KETTLE", 96),
            _ => throw new ArgumentOutOfRangeException(nameof(recipe))
        };
        StandingSign(x - recipe.Side * (116 + width / 2), y - 13, name, width);
    }

    private void StandingSign(int x, int y, string name, int width)
    {
        if (width < 80) SignPost(x);
        else
        {
            SignPost(x - width / 2 + 13);
            SignPost(x + width / 2 - 13);
        }
        Nameplate(x, y, name, width);

        void SignPost(int center)
        {
            Shadow(center, y + 30, 10, 3);
            d.Sprite(stations, Post, center, y + 16, 9, 30);
        }
    }

    private void Nameplate(int x, int y, string name, int width)
    {
        int left = x - width / 2;
        d.Box(left + 2, y - 13, width - 4, 28, 0x32190e);
        d.Box(left, y - 10, width, 22, 0x32190e);
        d.Box(left + 3, y - 11, width - 6, 23, 0x975025);
        d.Box(left + 4, y - 11, width - 8, 2, 0xe19a4c);
        d.Sprite(stations, Plank, x, y + 1, width - 4, 19);
        for (int side = -1; side <= 1; side += 2)
        {
            int nail = x + side * (width / 2 - 6);
            d.Oval(nail, y, 2, 3, 0x24150c);
            d.Oval(nail, y - 1, 2, 2, Brass);
        }
        d.SignText(name, x, y, width - 20);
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
