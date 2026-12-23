using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void DrawWell(Siege world)
    {
        int x = (int)world.Well.X, y = (int)world.Well.Y;
        d.Sprite(stations, Well, x, y - 32, 160, 125);
        Nameplate(x, y + 26, 141, "WELL");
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
        int inputs = x - recipe.Side * 80;
        d.Sprite(stations, Sign, x, y, 267, 48);
        d.Text(name, x + recipe.Side * 42, y - 9, 2, Cream, max: 153);
        bool pair = recipe.Second != Item.None;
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

    private void Nameplate(int x, int y, int width, string name, Item icon = Item.None)
    {
        d.Sprite(stations, Sign, x, y, width, 43);
        int inset = icon == Item.None ? 0 : 18;
        if (icon != Item.None) Goods(icon, x - width / 2 + 29, y, 16);
        d.Text(name, x + inset, y - 9, 2, Cream, max: width - 28 - inset * 2);
    }
}
