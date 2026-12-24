using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void DrawWell(Siege world)
    {
        int x = (int)world.Well.X, y = (int)world.Well.Y;
        d.Sprite(stations, Well, x, y - 32, 160, 125);
        Nameplate(x, y + 26, "WELL");
    }

    private void StationSign(Machine machine)
    {
        var recipe = machine.Recipe;
        string name = recipe.Product switch
        {
            Item.Iron => "FORGE",
            Item.Arrows => "ARROW RACK",
            Item.Kit => "REPAIR BENCH",
            Item.Oil => "OIL KETTLE",
            _ => throw new ArgumentOutOfRangeException(nameof(machine))
        };
        int x = recipe.X, y = recipe.Y - 93;
        bool pair = recipe.Second != Item.None;
        int ingredientWidth = pair ? 74 : 32;
        int inputs = Nameplate(x, y, name, ingredientWidth, recipe.Side);
        Ingredient(recipe.First, pair ? inputs - 21 : inputs);
        if (pair)
        {
            d.Text("+", inputs, y - 9, 2, Gold);
            Ingredient(recipe.Second, inputs + 21);
        }

        void Ingredient(Item item, int center)
        {
            d.Oval(center, y, 16, 16, machine.Stock[(int)item] > 0 ? Teal : Red);
            d.Oval(center, y, 14, 14, Black);
            Goods(item, center, y, 11);
        }
    }

    // Return the center of the icon group, on the same side as the receiving bin.
    private int Nameplate(int x, int y, string name, int iconWidth = 0, int side = 1)
    {
        const int padding = 16;
        int gap = iconWidth > 0 ? 10 : 0;
        int textWidth = d.TextWidth(name, 2);
        int width = textWidth + iconWidth + gap + 2 * padding;
        d.Sprite(stations, Sign, x, y, width, iconWidth > 0 ? 48 : 43);
        d.Text(name, x + side * (iconWidth + gap) / 2, y - 9, 2, Cream);
        return x - side * (textWidth + gap) / 2;
    }
}
