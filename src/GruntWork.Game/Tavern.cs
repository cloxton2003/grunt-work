using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    internal const int TavernPhoneCenter = 1102;

    private void Tavern()
    {
        d.Sprite(tavern, tavern.Bounds, 464, 350, 928, 552);
        TavernPanel(0, 0, 1280, 76);
        d.Oval(85, 38, 33, 33, Black);
        d.Oval(85, 38, 30, 30, Gold);
        d.Oval(85, 38, 27, 27, Rust);
        d.Oval(85, 38, 25, 25, Gold);
        d.Text("01", 85, 24, 4, Black);
        d.Label("ASSEMBLE YOUR CREW", 408, 20, 5, Gold, 545);
        for (int i = -1; i <= 1; i++)
        {
            int x = 1004 + 16 * i, y = i == 0 ? 28 : 32;
            d.Oval(x, y, 6, 6, Gold);
            d.Oval(x, y + 15, 8, 7, Gold);
            d.Box(x - 8, y + 15, 16, 6, Gold);
        }
        d.Label($"{game.Team.Members.Count}/6 JOINED", 1142, 24, 4, Cream, 185);

        // Match the two rows of stools painted into the tavern.
        for (int i = 0; i < 3; i++) TavernSeat(i, 251 + i * 213, 320, true);
        foreach (var seat in game.Team.Members)
        {
            if (seat.Number >= 3) continue;
            int mug = seat.Number switch { 0 => 325, 1 => 469, _ => 611 };
            d.Oval(mug, 373, 34, 7, Black);
            d.Sprite(tankard, tankard.Bounds, mug, 336, 73, 78, flip: seat.Number == 2);
        }
        for (int i = 0; i < 3; i++) TavernSeat(i + 3, 210 + i * 254, 513, false);

        TavernJoinPanel();
        TavernPanel(0, 624, 1280, 96);
        var captain = game.Team.Captain;
        Icon(captain == null ? Glyph.Esc : KeysFor(captain.Device).Back, 69, 672);
        d.Label(captain == null ? "TITLE" : "LEAVE", 139, 661);
        d.Box(208, 654, 3, 36, Gold);
        Crown(251, 675);
        if (captain == null)
        {
            d.Text("FIRST TO JOIN IS CAPTAIN", 282, 661, 3, Gold, false);
            return;
        }
        d.Text($"P{captain.Number + 1} CAPTAIN", 282, 661, 3, Cream, false);
        TavernPanel(485, 639, 286, 66, button: true);
        Icon(KeysFor(captain.Device).Setup, 519, 672);
        d.Text("BACK TO MENU", 651, 661, 3, Black, max: 201);
        TavernPanel(792, 639, 458, 66, button: true);
        Icon(KeysFor(captain.Device).Confirm, 841, 672);
        d.Text("CHOOSE CHARACTERS", 1026, 658, 4, Black, max: 303);
        d.Line(1191, 672, 1216, 672, 5, Black);
        d.Line(1205, 661, 1217, 673, 5, Black);
        d.Line(1205, 683, 1217, 671, 5, Black);
    }

    private void TavernSeat(int number, int x, int y, bool behindTable)
    {
        var seat = game.Team.Members.FirstOrDefault(s => s.Number == number);
        if (seat == null)
        {
            d.Label("+", x, y - 18, 5);
            return;
        }

        if (behindTable)
            Bust(RecruitArt.For(seat.Character.Talent, number), seat.Look, x, 348, 34, x > 464 ? -1 : 1);
        else
        {
            d.Oval(x, y + 10, 64, 13, Black);
            DrawRecruit(seat, x, y + 15, 23, face: x > 464 ? -1 : 1);
        }

        int badge = behindTable ? 114 : 574;
        uint color = Seats[number];
        bool captain = seat == game.Team.Captain;
        int tip = behindTable ? 1 : -1;
        for (int i = 0; i < 13; i++)
            d.Box(x - 13 + i, badge + tip * (22 + i), 26 - 2 * i, 1, color);
        d.Panel(x - 82, badge - 25, 164, 50, color, Pine);
        if (captain) Crown(x - 55, badge + 2);
        d.Label($"P{number + 1}", x - (captain ? 14 : 33), badge - 14, 4, color);
        d.Box(x + 14, badge - 13, 2, 26, color);
        DeviceIcon(seat.Device, x + 47, badge);
    }

    private void TavernJoinPanel()
    {
        const int x = TavernPhoneCenter;
        TavernPanel(924, 76, 356, 548);
        d.Label("JOIN WITH PHONE", x, 96, 4, Gold, 303);
        // PhonePanel draws the rotating code and LAN address in the space above the instructions.
        d.Label("USE THE SAME WI-FI", x, 414, 3, Cream, 301);
        d.Label("SCAN AND TAP JOIN", x, 444, 3, Cream, 301);
        d.Box(x - 142, 484, 120, 2, Gold);
        d.Box(x + 22, 484, 120, 2, Gold);
        Crown(x, 487);
        DeviceIcon(null, x - 113, 522);
        DeviceIcon("WASD", x - 113, 573);
        d.Box(x - 72, 506, 2, 32, Gold);
        d.Box(x - 72, 557, 2, 32, Gold);
        Icon(Glyph.A, x - 35, 522);
        d.Label("JOIN", x + 30, 511);
        Keycap("SPACE", x - 15, 76);
        Keycap("ENTER", x + 68, 76);
        Keycap("U", x + 130, 32);

        void Keycap(string name, int center, int width)
        {
            d.Box(center - width / 2, 558, width, 30, Cream);
            d.Text(name, center, 566, 2, Black, max: width - 10);
        }
    }

    // Nine-slice the painted plaques so the rivets stay round on both bars and the tall sidebar.
    private void TavernPanel(int x, int y, int width, int height, bool button = false)
    {
        int top = button ? 458 : 36;
        int corner = button ? 19 : 30;
        ReadOnlySpan<int> sourceX = [5, 116, 1658, 1769];
        ReadOnlySpan<int> sourceY = [top, top + 111, top + 281, top + 392];
        ReadOnlySpan<int> targetX = [x, x + corner, x + width - corner, x + width];
        ReadOnlySpan<int> targetY = [y, y + corner, y + height - corner, y + height];
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                int w = targetX[col + 1] - targetX[col], h = targetY[row + 1] - targetY[row];
                d.Sprite(tavernPanels, new(sourceX[col], sourceY[row],
                    sourceX[col + 1] - sourceX[col], sourceY[row + 1] - sourceY[row]),
                    targetX[col] + w / 2f, targetY[row] + h / 2f, w, h);
            }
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
