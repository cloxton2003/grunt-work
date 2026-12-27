using GruntWork.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void Bust(RecruitArt art, Outfit look, int x, int bottom, int size, int face = 1)
    {
        // Align the eyes rather than the feet in the gallery. Leave room for shoulders.
        float scale = size / 10f;
        DrawBody(art, look, x, bottom + scale * (HeadHeight(art) - 31), scale,
            face, default, 0, bottom);
    }

    private int DiscoColor(int seat) => (seat + (game.Settings.ReducedMotion ? 0 : time / 24)) % Ink.Seats.Length;

    private Vector2 DrawRecruit(Seat seat, int x, int y, int size, bool walking = false,
        float arm = 0, int face = 1, bool working = false)
    {
        var art = RecruitArt.For(seat.Character.Talent, seat.Number);
        var motion = art.Animate(time, walking, working || game.Settings.ReducedMotion);
        var cheats = game.Page == Page.Yard ? game.ActiveCheats : Cheat.None;
        var look = cheats.HasFlag(Cheat.DiscoSiege) ? seat.Look with { Coat = DiscoColor(seat.Number) } : seat.Look;
        float scale = size / 10f * (cheats.HasFlag(Cheat.LittleGrunts) ? .5f : 1);
        return DrawBody(art, look, x, y, scale, face, motion, arm, null, cheats);
    }

    private static float HeadHeight(RecruitArt art) => 8 + art.Body.Height * .75f + art.HeadSize * .29f;

    // Return the front fist in world coordinates so gathering tools follow every build.
    private Vector2 DrawBody(RecruitArt art, Outfit look, float x, float y, float scale,
        int face, OrcMotion motion, float arm, int? cropBottom, Cheat cheats = Cheat.None)
    {
        void Part(Texture2D sheet, Rectangle source, float dx, float dy, float width, float height,
            bool mirror = false, float angle = 0)
        {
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
            d.Sprite(sheet, source, x + dx * scale * face, y + dy * scale,
                width * scale, height * scale, mirror != (face < 0), angle * face);
        }

        var body = art.Body;
        float chest = -8 - body.Height / 2f - motion.Rise;
        float lean = body.Lean + motion.Sway;
        float shoulder = body.Waist * .49f;
        if (cropBottom == null)
        {
            for (int side = -1; side <= 1; side += 2)
                Part(crew, new(972, 48, 275, 285), side * (body.Waist * .26f + motion.Step),
                    -9 - Math.Max(0, motion.Lift * side), 20, 19, side < 0, motion.Step * side * .03f);
        }
        Part(outfits, Costumes.Tunic(look.Coat), lean / 3, chest, body.Waist, body.Height,
            angle: cropBottom == null ? lean * .018f : 0);
        Vector2 wrist = default;
        for (int side = -1; side <= 1; side += 2)
        {
            float lift = (side > 0 ? arm : arm * .6f) - motion.Swing * side;
            float angle = -side * lift * .061f;
            float ax = lean / 2 + side * (shoulder + lift * .24f);
            float ay = chest - lift * .48f;
            Part(outfits, Costumes.Arm(look.Skin), ax, ay, body.ArmWidth, body.ArmLength, side > 0, angle);
            if (look.Trinket == 1)
                Part(crew, new(10, 965, 300, 268), lean / 2 + shoulder * side, chest - 11, 23, 19, side > 0);
            if (side > 0)
            {
                float grip = body.ArmLength * .32f;
                wrist = new(x + face * scale * (ax - grip * MathF.Sin(angle)),
                    y + scale * (ay + grip * MathF.Cos(angle)));
            }
        }

        const int cell = Costumes.FaceSize;
        var source = new Rectangle(art.Cell % 6 * cell, art.Cell / 6 * cell, cell, cell);
        float head = art.HeadSize * (cheats.HasFlag(Cheat.BigNoggin) ? 1.75f : 1);
        float wobble = cheats.HasFlag(Cheat.Bobbleheads) ? Wave(10, 5) : 0;
        Part(faces[look.Skin], source, lean + wobble, -HeadHeight(art) - motion.Rise - (head - art.HeadSize) * .29f,
            head, head, angle: motion.Tilt + wobble * .035f);
        return wrist;
    }
}
