using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

// tools/Lettering.ps1 bakes eight columns starting at ASCII space. Only captions include lowercase.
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

    private int Index(char c, bool preserveCase)
    {
        int index = (preserveCase ? c : char.ToUpperInvariant(c)) - ' ';
        return index >= 0 && index < metrics.Advances.Length ? index : '?' - ' ';
    }

    private float Advance(char c, bool preserveCase) => c == ' ' ? 32 : metrics.Advances[Index(c, preserveCase)] + 2;

    private float Width(string value, bool preserveCase)
    {
        float width = 0;
        foreach (char c in value) width += Advance(c, preserveCase);
        return width;
    }

    public int Measure(string value, int height, bool preserveCase = false) =>
        (int)Math.Ceiling(Width(value, preserveCase) * height / metrics.Height);

    public void Draw(SpriteBatch batch, string value, float x, float y, int height, Color color, bool center, int max,
        bool preserveCase = false)
    {
        if (value.Length == 0) return;
        float width = Width(value, preserveCase);
        float scale = height / metrics.Height;
        float horizontal = Math.Min(scale, max / width);
        if (center) x -= width * horizontal / 2;
        foreach (char c in value)
        {
            if (c != ' ')
            {
                int index = Index(c, preserveCase);
                var source = new Rectangle(index % 8 * 144, index / 8 * 144, 144, 144);
                batch.Draw(atlas, new Vector2(x, y + height), source, color, 0, new Vector2(10, 98),
                    new Vector2(horizontal, scale), SpriteEffects.None, 0);
            }
            x += Advance(c, preserveCase) * horizontal;
        }
    }
}
