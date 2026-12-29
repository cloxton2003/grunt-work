using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private enum Glyph { LB, V, H, Ins, C, R, M, N, Del, End, Y, X, Space, Enter, U, Q, O, P, LeftShift, RightShift, Backspace, A, B, Menu, Esc, Alt, Horizontal, Vertical }

    private static (Glyph Confirm, Glyph Back, Glyph Start, Glyph Customize, Glyph Setup) KeysFor(string? device) => device switch
    {
        "WASD" => (Glyph.Space, Glyph.Q, Glyph.LeftShift, Glyph.C, Glyph.R),
        "ARROWS" => (Glyph.Enter, Glyph.RightShift, Glyph.Backspace, Glyph.Del, Glyph.End),
        "IJKL" => (Glyph.U, Glyph.O, Glyph.P, Glyph.M, Glyph.N),
        _ => (Glyph.A, Glyph.B, Glyph.Menu, Glyph.Y, Glyph.X)
    };

    private static Glyph InfoKey(string? device) => device switch
    {
        "WASD" => Glyph.V, "IJKL" => Glyph.H, "ARROWS" => Glyph.Ins, _ => Glyph.LB
    };

    private void Icon(Glyph key, int x, int y)
    {
        void Arrow(int dx, int dy)
        {
            int u = x + dx * 8, v = y + dy * 8;
            d.Line(x, y, u, v, 2, Black);
            for (int sign = -1; sign <= 1; sign += 2)
                d.Line(u, v, u - dx * 5 + sign * dy * 5, v - dy * 5 + sign * dx * 5, 2, Black);
        }

        if (key is Glyph.A or Glyph.B or Glyph.Menu or Glyph.Y or Glyph.X)
        {
            d.Oval(x, y, 14, 14, Black);
            d.Oval(x, y, 12, 12, key switch
            {
                Glyph.A => Teal, Glyph.B => Red, Glyph.Y => Gold, Glyph.X => Seats[1], _ => Cream
            });
            if (key == Glyph.Menu)
            {
                for (int i = -4; i <= 4; i += 4) d.Box(x - 6, y + i, 12, 2, Black);
            }
            else d.Text(key.ToString(), x, y - 7, 2, Black);
            return;
        }

        int half = key == Glyph.Space ? 23 : key is Glyph.LeftShift or Glyph.RightShift ? 20 : 15;
        d.Box(x - half, y - 12, half * 2, 26, Black);
        d.Box(x - half + 2, y - 10, half * 2 - 4, 21, Cream);
        switch (key)
        {
            case Glyph.Space:
                d.Box(x - 14, y + 2, 28, 2, Black);
                d.Box(x - 14, y - 3, 2, 6, Black);
                d.Box(x + 12, y - 3, 2, 6, Black);
                break;
            case Glyph.Enter:
                d.Line(x, y, x + 8, y, 2, Black);
                d.Box(x + 6, y - 7, 2, 7, Black);
                Arrow(-1, 0);
                break;
            case Glyph.Backspace:
                d.Line(x, y, x + 8, y, 2, Black);
                Arrow(-1, 0);
                break;
            case Glyph.LeftShift:
            case Glyph.RightShift:
                d.Text(key == Glyph.LeftShift ? "L" : "R", x - 10, y - 7, 2, Black);
                x += 6;
                Arrow(0, -1);
                d.Box(x - 1, y, 2, 6, Black);
                break;
            case Glyph.Vertical: Arrow(0, -1); Arrow(0, 1); break;
            case Glyph.Horizontal: Arrow(-1, 0); Arrow(1, 0); break;
            default: d.Text(key.ToString().ToUpperInvariant(), x, y - 7, 2, Black, max: 23); break;
        }
    }

    private void Prompt(Glyph key, string action, int x, int y = 668)
    {
        Icon(key, x, y);
        d.Text(action, x + 30, y - 7, 2, Cream, false);
    }

    private void ConfirmPrompt(string action, int x, int y)
    {
        Icon(Glyph.Space, x - 105, y);
        Icon(Glyph.Enter, x - 64, y);
        Icon(Glyph.U, x - 30, y);
        Prompt(Glyph.A, action, x + 4, y);
    }

    private void Palette(bool skin, int selected, int x, int y)
    {
        d.Sprite(outfits, skin ? Costumes.Head(selected) : Costumes.Tunic(selected), x - 63, y, 22, 20);
        for (int i = 0; i < 6; i++)
        {
            int u = x - 38 + i * 21;
            d.Oval(u, y, 10, 10, Black);
            if (i == selected) d.Oval(u, y, 9, 9, Cream);
            int radius = i == selected ? 6 : 8;
            d.Oval(u, y, radius, radius, Costumes.Swatch(skin, i));
        }
    }
}
