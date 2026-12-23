using GruntWork.Core;
using Microsoft.Xna.Framework;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Rectangle[] Hats =
    [
        new(13, 370, 280, 256), new(306, 385, 320, 236), new(625, 413, 311, 236), new(954, 368, 288, 251),
        new(0, 641, 314, 286), new(315, 650, 311, 280), new(628, 663, 301, 253), new(932, 655, 322, 257)
    ];

    private void Orc(Outfit look, int x, int y, int size, int stride = 0, int arm = 0, int face = 1, int? cropBottom = null)
    {
        float scale = size / 10f;
        // Keep the feet anchored and scale the whole outfit, including portrait crops.
        float breadth = look.Trinket switch { 1 => 1.27f, 2 => .88f, 3 => 1.12f, _ => 1 };
        scale *= look.Trinket switch { 1 => .92f, 2 => 1.07f, 3 => .86f, _ => 1 };
        float bob = Math.Abs(stride) * .6f;
        void Part(Rectangle source, float dx, float dy, float width, float height,
            bool mirror = false, float angle = 0, bool dyed = false)
        {
            // Portraits share the live outfit, cropped at the chest without clipping the whole batch.
            if (cropBottom is int bottom)
            {
                float visible = (bottom - y) / scale - dy + height / 2;
                if (visible <= 0) return;
                if (visible < height)
                {
                    source.Height = (int)Math.Ceiling(source.Height * visible / height);
                    dy -= (height - visible) / 2;
                    height = visible;
                }
            }
            d.Sprite(dyed ? outfits : crew, source, x + dx * scale * breadth * face, y + dy * scale,
                width * scale * breadth, height * scale, mirror != (face < 0), angle * face);
        }

        for (int side = -1; side <= 1; side += 2)
            Part(new(972, 48, 275, 285), (10 + stride * .6f) * side, -9 - Math.Max(0, stride * side),
                20, 19, side < 0, stride * .04f);
        Part(Costumes.Tunic(look.Coat), 0, -25 - bob, 38, 34, dyed: true);
        for (int side = -1; side <= 1; side += 2)
        {
            float lift = (side > 0 ? arm : arm * .6f) + stride * side;
            Part(Costumes.Arm(look.Skin), side * (22 + lift * .24f), -25 - bob - lift * .48f,
                19, 35, side > 0, -side * lift * .061f, dyed: true);
            if (look.Trinket == 1)
                Part(new(10, 965, 300, 268), side * 21, -36 - bob, 23, 19, side > 0);
        }

        float head = -49 - bob;
        Part(Costumes.Head(look.Skin), 1, head, 51, 43, dyed: true);
        if (look.Trinket == 2)
            Part(new(319, 992, 301, 193), -4, head - 6, 35, 17, true);
        if (look.Trinket == 3)
            Part(new(690, 1025, 184, 154), 2, head + 2, 12, 10);

        var hat = Hats[look.Hat];
        switch (look.Hat)
        {
            case 0: Part(hat, 1, head - 19, 36, 27); break;
            case 1: Part(hat, 0, head - 20, 58, 26); break;
            case 2: Part(hat, -6, head - 12, 53, 24); break;
            case 3: Part(hat, 1, head - 19, 40, 28); break;
            case 4: Part(hat, 1, head - 22, 45, 27); break;
            case 5: Part(hat, 1, head - 16, 56, 34); break;
            case 6: Part(hat, 1, head - 22, 46, 28); break;
            case 7: Part(hat, 1, head - 21, 46, 27); break;
        }
    }

    private void Player(Seat seat)
    {
        int x = (int)seat.Position.X, y = (int)seat.Position.Y;
        d.Oval(x, y, 37, 14, Black);
        d.Oval(x, y, 34, 12, Seats[seat.Number]);
        d.Oval(x, y, 28, 8, Black);
        var move = game.For(seat).Move;
        Orc(seat.Look, x, y, 10, move.Length() > .1f ? Wave(5, 5) : 0, 0, move.X < 0 ? -1 : 1);
        d.Mark(seat.Number, x, y - 98);
    }
}
