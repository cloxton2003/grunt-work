using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void Tavern()
    {
        var captain = game.Team.Captain;
        d.Panel(18, 16, 1244, 58, Gold, Pine);
        d.Text("01  ASSEMBLE YOUR CREW", 46, 29, 4, Gold, false);
        d.Label($"{game.Team.Members.Count}/6 JOINED", 1120, 34);

        (int X, int Y)[] stools = [(325, 280), (585, 280), (117, 414), (793, 414), (325, 565), (585, 565)];
        for (int i = 0; i < stools.Length; i++)
        {
            if (i == 2) TavernTable();
            var (x, y) = stools[i];
            var seat = game.Team.Members.FirstOrDefault(s => s.Number == i);
            d.Oval(x, y + 61, 96, 14, Black);
            for (int leg = -1; leg <= 1; leg += 2)
            {
                d.Line(x + leg * 50, y, x + leg * 65, y + 61, 22, 0x341b13);
                d.Line(x + leg * 50, y, x + leg * 65, y + 58, 12, 0x98502a);
            }
            d.Oval(x, y + 8, 89, 34, 0x35190f);
            d.Oval(x, y, 88, 31, Brass);
            d.Oval(x, y, 82, 26, 0x844322);
            if (seat == null)
            {
                d.Label("+", x, y - 18, 5, Cream);
                continue;
            }
            Orc(seat.Look, x, y + 13, 17, arm: 7, face: x < 455 ? 1 : -1);
            // Keep the near seats' badges off the tabletop.
            int badgeY = i >= 4 ? y + 25 : y - 198;
            d.Panel(x - 85, badgeY, 170, 44, Seats[i], Pine);
            if (seat == captain) Crown(x - 57, badgeY + 24);
            d.Label($"P{i + 1}", x - 16, badgeY + 11, 3, Seats[i]);
            DeviceIcon(seat.Device, x + 47, badgeY + 22);
        }

        d.Panel(898, 82, 364, 560, Gold, Pine);
        d.Label("JOIN WITH PHONE", 1080, 102, 4, Gold, 325);
        d.Label("USE THE SAME WI-FI", 1080, 497, 3, Cream, 310);
        d.Label("SCAN AND TAP JOIN", 1080, 529, 3, Cream, 310);
        d.Box(928, 571, 304, 3, Brass);
        ConfirmPrompt("JOIN", 1092, 606);

        d.Panel(18, 650, 1244, 56, Brass, Pine);
        if (captain == null)
        {
            Prompt(Glyph.Esc, "TITLE", 64, 677);
            d.Label("FIRST TO JOIN IS CAPTAIN", 833, 668, 3, Gold);
            return;
        }
        var keys = KeysFor(captain.Device);
        Prompt(keys.Back, "LEAVE", 64, 677);
        Crown(330, 679);
        d.Label($"P{captain.Number + 1} CAPTAIN", 440, 670, 2, Gold);
        Prompt(keys.Confirm, "CHOOSE CHARACTERS", 930, 677);
    }

    private void TavernTable()
    {
        d.Oval(455, 422, 265, 94, Black);
        d.Oval(455, 378, 260, 99, 0x391c14);
        d.Oval(455, 362, 260, 99, Brass);
        d.Oval(455, 362, 251, 92, 0x633319);
        for (int row = -3; row <= 3; row++)
        {
            int y = 362 + row * 25;
            int half = (int)(240 * Math.Sqrt(1 - row * row / 14.0));
            for (int offset = -11; offset <= 10; offset++)
            {
                double height = (row * 25 + offset) / 92.0;
                int span = (int)(250 * Math.Sqrt(1 - height * height));
                d.Box(455 - span, y + offset, span * 2, 1, row % 2 == 0 ? 0xa45a2cu : 0x914924u);
            }
            d.Line(490 - half, y - 8, 420 + half, y - 8, 2, 0xcb8142);
            for (int side = -1; side <= 1; side += 2)
                d.Oval(455 + side * (half - 9), y, 3, 3, Black);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            int x = 455 + side * 107;
            d.Oval(x, 362, 24, 9, 0x572812);
            d.Oval(x + 15, 345, 11, 12, Brass);
            d.Oval(x + 15, 345, 6, 7, 0x633319);
            d.Box(x - 15, 330, 30, 32, Brass);
            d.Box(x - 13, 336, 26, 20, 0x643119);
            d.Oval(x, 330, 16, 7, Cream);
            d.Oval(x - 9, 334, 5, 9, Cream);
        }
        Crown(455, 360);
    }

    private void DeviceIcon(string? device, int x, int y)
    {
        if (device?.StartsWith("Phone ", StringComparison.Ordinal) == true)
        {
            d.Box(x - 9, y - 14, 18, 28, Cream);
            d.Box(x - 6, y - 11, 12, 18, Pine);
            d.Oval(x, y + 10, 2, 2, Pine);
        }
        else if (device is "WASD" or "ARROWS" or "IJKL")
        {
            d.Box(x - 19, y - 10, 38, 20, Cream);
            for (int i = 0; i < 12; i++)
                d.Box(x - 16 + i % 6 * 6, y - 7 + i / 6 * 6, 4, 4, Pine);
            d.Box(x - 10, y + 5, 20, 3, Pine);
        }
        else
        {
            d.Box(x - 12, y - 9, 24, 15, Cream);
            for (int side = -1; side <= 1; side += 2)
                d.Oval(x + side * 13, y + 2, 8, 12, Cream);
            d.Box(x - 15, y - 2, 10, 3, Pine);
            d.Box(x - 12, y - 5, 3, 10, Pine);
            d.Oval(x + 9, y + 2, 2, 2, Pine);
            d.Oval(x + 14, y - 3, 2, 2, Pine);
        }
    }
}
