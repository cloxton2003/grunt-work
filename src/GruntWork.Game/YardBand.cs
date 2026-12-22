using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    // Screen-edge scenery, below the walking limit and clear of incident captions.
    private void YardBand()
    {
        const int floor = 715;
        int beat = Wave(7, 5);
        Shadow(310, floor, 78, 5);
        Orc(new Outfit(2, 1, 5, 0), 258, floor, 6, arm: beat);
        Orc(new Outfit(4, 0, 1, 2), 310, floor, 6, arm: -beat);
        Orc(new Outfit(1, 2, 3, 0), 362, floor, 6, arm: Wave(4, 10), face: -1);

        WarDrum(258, floor, beat);
        d.Sprite(docks, Anvil, 310, floor - 9, 35, 22);
        d.Sprite(workshop, Hammer, 320, floor - 32 + beat, 18, 19, angle: -.5f + beat * .07f);
        HurdyGurdy(362, floor - 12);
    }

    private void WarDrum(int x, int y, int beat)
    {
        d.Box(x - 17, y - 16, 34, 17, Black);
        d.Box(x - 15, y - 16, 30, 15, Rust);
        for (int i = -15; i < 15; i += 10)
        {
            d.Line(x + i, y - 14, x + i + 5, y - 2, 2, Brass);
            d.Line(x + i + 5, y - 2, x + i + 10, y - 14, 2, Brass);
        }
        d.Oval(x, y - 16, 18, 6, Black);
        d.Oval(x, y - 16, 16, 4, 0xe6bb82);
        for (int side = -1; side <= 1; side += 2)
        {
            int tip = y - 26 + side * beat;
            d.Rod(x + side * 17, y - 13, x + side * 7, tip, 2, Brass);
            d.Oval(x + side * 7, tip, 4, 4, Cream);
        }
    }

    private void HurdyGurdy(int x, int y)
    {
        d.Rod(x, y, x + 20, y - 7, 5, Brass);
        d.Oval(x - 4, y, 15, 11, Black);
        d.Oval(x - 4, y, 13, 9, 0xbb692f);
        d.Box(x - 9, y - 6, 21, 8, Black);
        for (int key = -7; key < 12; key += 4)
            d.Box(x + key, y - 5, 3, 5, Cream);
        d.Line(x - 12, y + 3, x + 10, y + 3, 1, Gold);
        double angle = game.Settings.ReducedMotion ? 0 : time / 6.0;
        int knobX = x - 21 + (int)(3 * Math.Cos(angle));
        int knobY = y + (int)(6 * Math.Sin(angle));
        d.Line(x - 15, y, knobX, knobY, 3, Brass);
        d.Oval(knobX, knobY, 3, 3, Gold);
    }
}
