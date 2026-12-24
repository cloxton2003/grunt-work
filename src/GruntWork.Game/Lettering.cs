using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

// tools/Lettering.ps1 bakes ASCII space through underscore in eight columns.
internal sealed class Lettering
{
    private sealed record Metrics(float Height, float[] Advances);
    private readonly Metrics metrics;
    private readonly Texture2D atlas;

    public Lettering(Ink ink, string name)
    {
        metrics = JsonSerializer.Deserialize<Metrics>(File.ReadAllText(Ink.ArtPath(name + ".json")))
            ?? throw new InvalidDataException(name);
        atlas = ink.LoadSheet(name);
    }

    private static int Index(char c)
    {
        char upper = char.ToUpperInvariant(c);
        return upper is >= ' ' and <= '_' ? upper - ' ' : '?' - ' ';
    }

    private float Advance(char c) => c == ' ' ? 32 : metrics.Advances[Index(c)] + 2;

    private float Width(string value)
    {
        float width = 0;
        foreach (char c in value) width += Advance(c);
        return width;
    }

    public int Measure(string value, int height) => (int)Math.Ceiling(Width(value) * height / metrics.Height);

    public void Draw(SpriteBatch batch, string value, float x, float y, int height, Color color, bool center, int max)
    {
        if (value.Length == 0) return;
        float width = Width(value);
        float scale = height / metrics.Height;
        float horizontal = Math.Min(scale, max / width);
        if (center) x -= width * horizontal / 2;
        foreach (char c in value)
        {
            if (c != ' ')
            {
                int index = Index(c);
                var source = new Rectangle(index % 8 * 144, index / 8 * 144, 144, 144);
                batch.Draw(atlas, new Vector2(x, y + height), source, color, 0, new Vector2(10, 98),
                    new Vector2(horizontal, scale), SpriteEffects.None, 0);
            }
            x += Advance(c) * horizontal;
        }
    }
}
