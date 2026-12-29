using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

// The head, tunic and arm share the first strip. Each is sampled independently
// so changing a skin never changes a saved coat, and vice versa.
internal static class Costumes
{
    private const int Width = 896, Height = 360;
    private static readonly Color[] Skin = [
        new(178, 189, 73), new(38, 205, 159), new(81, 152, 241),
        new(242, 111, 47), new(204, 88, 209), new(248, 208, 91)
    ];
    private static readonly Color[] Coat = [
        new(198, 62, 40), new(53, 123, 170), new(139, 77, 153),
        new(24, 135, 124), new(215, 145, 48), new(79, 86, 111)
    ];

    public static uint Swatch(bool skin, int index)
    {
        var color = (skin ? Skin : Coat)[index];
        return (uint)(color.R << 16 | color.G << 8 | color.B);
    }

    public static Rectangle Head(int skin) => new(10, skin * Height + 34, 302, 305);
    public static Rectangle Tunic(int coat) => new(320, coat * Height + 43, 299, 304);
    public static Rectangle Arm(int skin) => new(687, skin * Height, 206, 360);

    public const int FaceSize = 192;

    public static Texture2D[] CreateFaces(Ink ink)
    {
        using var source = ink.ReadSource("recruits");
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        var dyed = new Color[pixels.Length];
        var sheets = new Texture2D[Skin.Length];
        for (int skin = 0; skin < Skin.Length; skin++)
        {
            var pigment = Skin[skin].ToVector3();
            for (int i = 0; i < pixels.Length; i++)
            {
                dyed[i] = DyeFace(pixels[i], pigment, i % source.Width % FaceSize, i / source.Width % FaceSize);
            }
            sheets[skin] = ink.Sheet(source.Width, source.Height, dyed);
        }
        return sheets;
    }

    public static Color DyeFace(Color c, Vector3 pigment, int x, int y)
    {
        // The portrait sheet uses chartreuse skin, slightly yellower than the arms.
        // Exclude warm gold, hair and ivory; retain the original ink and highlights.
        float saturation = c.G * .78f - c.B;
        // Noses and cheeks are painted warmer than the rest of the skin.
        float edge = Math.Min(69 - Math.Abs(x - 96), 42 - Math.Abs(y - 100));
        float warmth = 1.27f + .21f * Math.Clamp(edge / 18, 0, 1);
        float strength = Math.Clamp(Math.Min(saturation, c.G * warmth - c.R) / 21, 0, 1);
        var wash = new Color(new Vector4(pigment * (c.G / 193f), c.A / 255f));
        return Color.Lerp(c, wash, strength);
    }

    public static Texture2D Create(Ink ink, Texture2D crew)
    {
        var strip = new Color[Width * Height];
        crew.GetData(0, new Rectangle(0, 0, Width, Height), strip, 0, strip.Length);
        var colors = new Color[strip.Length * Skin.Length];
        for (int i = 0; i < strip.Length; i++)
        {
            var original = strip[i];
            if (original.A == 0) continue;
            bool cloth = i % Width is >= 320 and < 620;
            // Sample the red dye or olive skin. Keep ink, tusks, leather and metal intact.
            float mask = cloth ? original.R - original.G - (original.G - original.B) * 1.6f
                : original.G - original.B - Math.Max(0, original.R - original.G) * 3;
            float strength = Math.Clamp((mask - 6) / 40, 0, 1);
            float light = cloth ? original.R / 198f : original.G / 180f;
            for (int n = 0; n < Skin.Length; n++)
            {
                var pigment = cloth ? Coat[n] : Skin[n];
                var wash = new Color(new Vector4(pigment.ToVector3() * light, original.A / 255f));
                colors[i + n * strip.Length] = Color.Lerp(original, wash, strength);
            }
        }
        return ink.Sheet(Width, Height * Skin.Length, colors);
    }
}
