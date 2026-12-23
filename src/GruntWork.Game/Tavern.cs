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

        for (int i = 0; i < 6; i++)
        {
            int x = 168 + i % 3 * 290, y = 286 + i / 3 * 279;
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
            Orc(seat.Look, x, y + 7, 18);
            d.Panel(x - 85, y - 198, 170, 44, Seats[i], Pine);
            if (seat == captain) Crown(x - 57, y - 174);
            d.Label($"P{i + 1}", x - 16, y - 187, 3, Seats[i]);
            DeviceIcon(seat.Device, x + 47, y - 176);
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
