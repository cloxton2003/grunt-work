using GruntWork.Core;
using Microsoft.Xna.Framework;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Rectangle WoodAxe = new(137, 841, 201, 401),
        MiningPick = new(460, 842, 330, 400), Paddle = new(960, 832, 163, 412);

    private void WorkingOrc(Worker worker, int x, int y)
    {
        int size = worker.Character.Talent == Talent.Cute ? 8 : 10;
        int stride = worker.Motion.LengthSquared() > .01f ? Wave(4, 4) : 0;
        var target = worker.Repairing?.Position ?? worker.Focus?.At;
        if (worker.Stroke == 0 || target == null || worker.Stumble > 0)
        {
            int arm = worker.Count > 0 ? 7 : 0;
            if (worker.Stumble > 0) { arm = 24; size -= 2; }
            Orc(worker.Seat.Look, x, y, size, stride, arm, worker.Facing);
            return;
        }

        int face = x < target.Value.X ? 1 : -1;
        float scale = size / 10f;
        float t = game.Settings.ReducedMotion ? .5f : worker.Stroke;
        Item task = worker.Focus switch
        {
            null => Item.None,
            { Machine: null } pad => pad.Item,
            { Machine.Jammed: > 0 } => Item.None,
            var pad => pad.Machine.Recipe.Product
        };
        bool stirring = task is Item.Tar or Item.Oil;
        // A slow lift, committed downswing and short rebound. The simulation emits
        // the impact and sound on the same contact frame, even during a cargo swap.
        float windup = Smooth(t / .53f);
        float hit = Smooth((t - .55f) / (Worker.Contact - .55f));
        float recoil = Smooth((t - Worker.Contact) / (1 - Worker.Contact));
        float cycle = MathF.Tau * t;
        float lift = stirring ? 12 + 7 * MathF.Cos(cycle) : 7 + 21 * windup - 28 * hit + 7 * recoil;
        int crouch = stirring ? 0 : (int)(4 * (hit - recoil));
        if (task == Item.Arrows)
        {
            // Draw the bundle across the lap and pull the binding tight.
            int pull = (int)(16 * (hit - recoil));
            Orc(worker.Seat.Look, x, y + crouch, size, stride, 8 + pull, face);
            Goods(Item.Arrows, x + 18 * face, y - 23 + crouch, 18);
            d.Rod(x + face * 17, y - 22, x + face * (27 + pull), y - 24 - pull, 2, Ink.Brass);
            return;
        }
        Orc(worker.Seat.Look, x, y + crouch, size, stride, (int)lift, face);

        // Rotate about the fist, not the centre of the tool sprite.
        float wristX = x + face * scale * (22 + lift * .24f + 10 * MathF.Sin(lift * .061f));
        float wristY = y + crouch + scale * (-25 - lift * .48f + 10 * MathF.Cos(lift * .061f));
        if (worker.Repairing != null)
        {
            WaterPail((int)wristX + face * 9, (int)wristY - 8);
            return;
        }
        float angle = .77f - .84f * windup + 1.15f * hit - .31f * recoil;
        if (stirring) angle = 2.23f + .38f * MathF.Sin(cycle);
        float reach = scale * 18;
        float u = wristX + face * MathF.Sin(angle) * reach;
        float v = wristY - MathF.Cos(angle) * reach;
        if (stirring)
        {
            Goods(task, x + face * 39, y - 7, 12);
            d.Sprite(docks, Paddle, u, v, 14 * scale, 49 * scale, face < 0, angle * face);
        }
        else if (task is Item.Log or Item.Ore)
        {
            int goodsX = x + face * (int)(54 * scale);
            Goods(task, goodsX, y - 6 + (int)(3 * (hit - recoil)), 15);
            if (t > .61f && t < Worker.Contact)
            {
                // Short arc following the blade through the fast part of the swing.
                for (int i = 1; i <= 5; i++)
                {
                    float a = angle - i * .09f;
                    d.Opacity = .54f - i * .09f;
                    d.Line((int)(wristX + face * 40 * scale * MathF.Sin(a)), (int)(wristY - 40 * scale * MathF.Cos(a)),
                        (int)(wristX + face * 40 * scale * MathF.Sin(a + .1f)), (int)(wristY - 40 * scale * MathF.Cos(a + .1f)), 3, Ink.Cream);
                }
                d.Opacity = 1;
            }
            if (task == Item.Log)
            {
                // The axe handle is left of centre on the sheet.
                u += face * 7 * scale * MathF.Cos(angle);
                v += 7 * scale * MathF.Sin(angle);
                d.Sprite(docks, WoodAxe, u, v, 30 * scale, 59 * scale, face < 0, angle * face);
            }
            else d.Sprite(docks, MiningPick, u, v, 48 * scale, 58 * scale, face < 0, angle * face);
        }
        else
        {
            Goods(task, x + face * (int)(49 * scale), y - 8, 12);
            d.Sprite(workshop, Hammer, u, v, 41 * scale, 45 * scale, face < 0, (angle - .61f) * face);
        }
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
