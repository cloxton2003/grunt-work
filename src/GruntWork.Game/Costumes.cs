using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

// The head, tunic and arm share the first strip. Each is sampled independently
// so changing a skin never changes a saved coat, and vice versa.
internal static class Costumes
{
    private const int Width = 896, Height = 360;
    private static readonly Color[] Skin = [
        new(178, 189, 73), new(82, 180, 148), new(121, 164, 207),
        new(214, 143, 77), new(192, 134, 185), new(195, 196, 124)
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
