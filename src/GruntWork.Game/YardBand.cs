using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void YardBand(Siege world)
    {
        int x = (int)world.Band.X, floor = (int)world.Band.Y + 37;
        d.YardAnchor(x, (int)world.Band.Y, CrewScale);
        int beat = Wave(7, world.RallyTicks > 0 ? 3 : 5);
        if (world.Map == Keep.Mudwall) d.Sprite(stations, Stage, x, floor - 35, 252, 113);
        if (!world.BandOccupied) BandSign(world, x, floor);
        Orc(new Outfit(4, 0, 1, 2), x - 62, floor, 6, arm: -beat);
        Orc(new Outfit(1, 2, 3, 0), x + 62, floor, 6, arm: Wave(4, 10), face: -1);
        d.Sprite(docks, Anvil, x - 62, floor - 9, 35, 22);
        d.Sprite(workshop, Hammer, x - 52, floor - 32 + beat, 18, 19, angle: -.5f + beat * .07f);
        HurdyGurdy(x + 62, floor - 12);
        if (!world.BandOccupied) WarDrum(x, floor - 19, null);

        if (world.RallyCharge is > 0 and < Siege.RallyCost)
            StationMeter(x, floor + 10, (float)world.RallyCharge / Siege.RallyCost, Gold);
    }

    private void BandSign(Siege world, int x, int floor)
    {
        string status = world switch
        {
            { RallyTicks: > 0 } => $"RALLY! {world.RallySeconds}s",
            { RallyCharge: Siege.RallyCost } => "ON BREAK",
            { Clock: < 0 } => "RALLY DRUM",
            _ => "STOP TO RALLY"
        };
        int crest = StationPlate(x, floor - 72, status, 185);
        d.Line(crest - 6, floor - 78, crest + 8, floor - 81, 4, Gold);
        for (int i = 0; i < 2; i++)
        {
            int note = crest - 6 + 13 * i;
            d.Box(note - 1, floor - 78 - i * 3, 3, 15, Gold);
            d.Oval(note - 3, floor - 64 - i * 3, 5, 4, Gold);
        }
    }

    private void RallyHud(Siege world)
    {
        if (world.RallyCharge == 0 || world.Cleared) return;
        if (world.RallyCharge < Siege.RallyCost)
        {
            d.Panel(20, 678, 360, 38);
            d.Text("RALLY / FASTER CREW AND CRAFTING", 200, 687, 3, Gold, max: 332);
            return;
        }
        if (world.RallyTicks == 0) return;

        string hint = (world.Tower(-1).ExtendedRally, world.Tower(1).ExtendedRally) switch
        {
            (false, false) => $"LOAD TOWERS +{Siege.EncoreSeconds}S EACH",
            (false, true) => $"LOAD LEFT +{Siege.EncoreSeconds}S",
            (true, false) => $"LOAD RIGHT +{Siege.EncoreSeconds}S",
            (true, true) => "DOUBLE ENCORE!"
        };
        d.Panel(20, 678, 360, 38, Gold);
        d.Text($"RALLY {world.RallySeconds}S", 87, 687, 3, Gold, max: 108);
        d.Box(151, 686, 2, 22, Brass);
        d.Text(hint, 265, 690, 2, Cream, max: 204);
    }

    private void WarDrum(int x, int y, int? beat)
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
        if (beat == null) return;
        for (int side = -1; side <= 1; side += 2)
        {
            int tip = y - 26 + side * beat.Value;
            d.Rod(x + side * 23, y - 34, x + side * 7, tip, 2, Brass);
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
