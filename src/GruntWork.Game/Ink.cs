using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

internal sealed class Ink : IDisposable
{
    public const int Resolution = 2;
    public const float YardScale = .9f, StationScale = .75f, CrewScale = .8f;
    public const uint Black = 0x211f1b, Cream = 0xfff4d9, Gold = 0xffc45c, Red = 0xff7250,
        Teal = 0x68e6ba, Muted = 0xc1beb0, Slate = 0x303b39, Brass = 0xb09462, Rust = 0x993a23;
    public static readonly uint[] Seats = [0xffda42, 0x55dfff, 0xff6b93, 0x91fb60, 0xcd9cff, 0xff9350];
    private readonly Lettering display, caption;
    private readonly Texture2D atlas;
    private readonly SpriteBatch batch;
    private readonly GraphicsDevice device;
    private readonly List<Texture2D> cached = [];
    public float Opacity = 1;
    private static readonly Rectangle Pixel = new(64, 64, 1, 1), Circle = new(0, 0, 128, 128);
    public static string ArtPath(string name) => Path.Combine(AppContext.BaseDirectory, "Art", name);

    public Ink(GraphicsDevice graphics)
    {
        device = graphics;
        batch = new(graphics);
        atlas = new(graphics, 128, 128);
        Color[] pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float distance = Vector2.Distance(new(x, y), new(63.5f));
                pixels[y * 128 + x] = Color.White * Math.Clamp(63.5f - distance, 0, 1);
            }
        atlas.SetData(pixels);
        display = new(this, "display");
        caption = new(this, "caption");
    }

    public void Begin(int resolution = Resolution) => batch.Begin(samplerState: SamplerState.LinearClamp,
        transformMatrix: Matrix.CreateScale(resolution, resolution, 1));
    public void End() => batch.End();

    // Keep each object's board anchor fixed while scaling its art and labels together.
    public void YardAnchor(int x, int y, float scale = YardScale)
    {
        batch.End();
        var transform = Matrix.CreateScale(scale, scale, 1)
            * Matrix.CreateTranslation(x * (1 - scale), y * (1 - scale), 0)
            * Matrix.CreateScale(Resolution, Resolution, 1);
        batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);
    }

    public void SignText(string name, int x, int y, int width, int height, uint color = Cream)
    {
        display.Draw(batch, name, x + 1, y - height / 2 + 2, height, Tint(0x32170c), true, width);
        display.Draw(batch, name, x, y - height / 2, height, Tint(color), true, width);
    }

    public Texture2D Load(string name)
    {
        var texture = ReadSource(name);
        cached.Add(texture);
        return texture;
    }

    public Texture2D ReadSource(string name) => Texture2D.FromFile(device, ArtPath(name + ".png"), DefaultColorProcessors.PremultiplyAlpha);

    public Texture2D LoadSheet(string name)
    {
        using var source = ReadSource(name);
        var colors = new Color[source.Width * source.Height];
        source.GetData(colors);
        return Sheet(source.Width, source.Height, colors);
    }

    // Filter the pen strokes before shrinking drawings down to the size of a pad icon.
    public Texture2D Sheet(int width, int height, Color[] pixels)
    {
        var sheet = new Texture2D(device, width, height, true, SurfaceFormat.Color);
        cached.Add(sheet);
        for (int level = 0; level < sheet.LevelCount; level++)
        {
            sheet.SetData(level, null, pixels, 0, width * height);
            int nextWidth = Math.Max(1, width / 2), nextHeight = Math.Max(1, height / 2);
            for (int y = 0; y < nextHeight; y++)
                for (int x = 0; x < nextWidth; x++)
                {
                    int i = 2 * (y * width + x);
                    int j = height > 1 ? i + width : i;
                    int right = width > 1 ? 1 : 0;
                    pixels[y * nextWidth + x] = Color.Lerp(Color.Lerp(pixels[i], pixels[i + right], .5f),
                        Color.Lerp(pixels[j], pixels[j + right], .5f), .5f);
                }
            width = nextWidth;
            height = nextHeight;
        }
        return sheet;
    }

    public void Scene(Texture2D texture) =>
        batch.Draw(texture, new Rectangle(0, 0, 1280, 720), Color.White);

    public void Sprite(Texture2D sheet, Rectangle source, float x, float y, float width, float height,
        bool flip = false, float angle = 0)
    {
        batch.Draw(sheet, new Vector2(x, y), source, Color.White * Opacity, angle,
            new Vector2(source.Width, source.Height) / 2, new Vector2(width / source.Width, height / source.Height),
            flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    private Color Tint(uint color) => new Color((int)(color >> 16), (int)(color >> 8 & 255), (int)(color & 255)) * Opacity;
    public void Box(int x, int y, int w, int h, uint color)
    {
        if (w > 0 && h > 0) batch.Draw(atlas, new Rectangle(x, y, w, h), Pixel, Tint(color));
    }
    public void Oval(int x, int y, int rx, int ry, uint color) =>
        batch.Draw(atlas, new Rectangle(x - rx, y - ry, 2 * rx, 2 * ry), Circle, Tint(color));
    public void Line(int x, int y, int u, int v, int width, uint color)
    {
        var delta = new Vector2(u - x, v - y);
        batch.Draw(atlas, new Vector2(x, y), Pixel, Tint(color), MathF.Atan2(delta.Y, delta.X),
            new Vector2(0, .5f), new Vector2(delta.Length(), width), SpriteEffects.None, 0);
    }
    public void Rod(int x, int y, int u, int v, int w, uint c)
    {
        Line(x, y, u, v, w + 5, Black);
        Line(x, y, u, v, w, c);
    }
    public void Panel(int x, int y, int w, int h, uint rim = Brass, uint fill = Slate)
    {
        Box(x + 3, y, w - 6, h + 2, Black);
        Box(x, y + 3, w, h - 4, Black);
        Box(x + 2, y + 4, w - 4, h - 8, fill);
        Box(x + 4, y + 2, w - 8, h - 4, fill);
        int weight = rim == Brass ? 1 : 2;
        Box(x + 7, y + 4, w - 14, weight, rim);
        Box(x + 7, y + h - 4 - weight, w - 14, weight, rim);
        Box(x + 4, y + 7, weight, h - 14, rim);
        Box(x + w - 4 - weight, y + 7, weight, h - 14, rim);
        for (int i = 0; i < 4; i++)
            Oval(x + ((i & 1) == 0 ? 6 : w - 6), y + (i < 2 ? 6 : h - 6), 2, 2, rim);
    }

    private Lettering Font(int scale) => scale >= 4 ? display : caption;
    public int TextWidth(string value, int scale) => Font(scale).Measure(value, 7 * scale);

    public void Text(string value, int x, int y, int scale = 3, uint color = Cream, bool center = true, int max = 1250)
    {
        Font(scale).Draw(batch, value, x, y, 7 * scale, Tint(color), center, max);
    }
    public void Caption(string text, int x, int y, int height, uint color, int max) =>
        caption.Draw(batch, text, x, y, height, Tint(color), false, max, preserveCase: true);

    public int CaptionWidth(string text, int height) => caption.Measure(text, height, preserveCase: true);

    public void Label(string text, int x, int y, int size = 3, uint color = Cream, int max = 1250, bool center = true)
    {
        Text(text, x + 2, y + 3, size, Black, center, max);
        Text(text, x, y, size, color, center, max);
    }
    public void Mark(int seat, int x, int y, int r = 14)
    {
        Oval(x, y, r + 3, r + 3, Black);
        uint c = Seats[seat];
        switch (seat)
        {
            case 0: Oval(x, y, r - 2, r - 2, c); break;
            case 1: Box(x - r + 3, y - r + 3, 2 * r - 6, 2 * r - 6, c); break;
            case 2: Line(x - r / 2, y - r / 2, x + r / 2, y + r / 2, (int)(r * 1.4), c); break;
            case 3:
                for (int i = 0; i < 2 * r; i++) Box(x - i / 2, y - r + i, i + 1, 1, c);
                break;
            case 4:
                Box(x - r, y - r / 3, r * 2, r * 2 / 3, c);
                Box(x - r / 3, y - r, r * 2 / 3, 2 * r, c);
                break;
            case 5:
                Line(x - r * 2 / 3, y - r * 2 / 3, x + r * 2 / 3, y + r * 2 / 3, r / 2, c);
                Line(x + r * 2 / 3, y - r * 2 / 3, x - r * 2 / 3, y + r * 2 / 3, r / 2, c);
                break;
        }
    }
    public void Dispose()
    {
        batch.Dispose();
        atlas.Dispose();
        foreach (var texture in cached) texture.Dispose();
    }
}
