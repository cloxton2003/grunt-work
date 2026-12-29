using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private const uint Pine = 0x102823;
    private const uint Lime = 0x96f76c;

    private void Lobby()
    {
        var members = game.Team.Members;
        var captain = game.Team.Captain;
        d.Panel(18, 16, 1244, 58, Gold, Pine);
        d.Text("02  CHOOSE YOUR ORC", 46, 29, 4, Gold, false);
        string difficulty = game.Relaxed ? "RELAXED" : "STANDARD";
        if (!game.Ranked) difficulty += " / UNRANKED";
        d.Text($"{game.Mode}  /  {game.Map}  /  {difficulty}",
            748, 36, 2, Cream, max: 390);
        CheckMark(1040, 45);
        d.Text($"{members.Count(s => s.Ready)}/{members.Count} READY", 1146, 34, 3);

        int rows = members.Count <= 3 ? 1 : 2;
        int columns = (members.Count + rows - 1) / rows;
        for (int i = 0; i < members.Count; i++)
        {
            var seat = members[i];
            int row = i / columns;
            int width = 1251 / Math.Min(columns, members.Count - row * columns);
            int x = 18 + i % columns * width, y = 79 + row * 155;
            int height = 310 / rows - 4;
            SelectionCard(seat, x, y, width - 7, height);
            Badge(seat.Number, x + 10, y + 10);
            if (seat == captain) Crown(x + 65, y + 24);
        }

        d.Panel(18, 390, 1244, 255, Gold, Pine);
        for (int i = 0; i < Roster.All.Length; i++)
            Portrait(i, 29 + i % Roster.Columns * 122, 396 + i / Roster.Columns * 82);

        d.Panel(18, 650, 1244, 56, Brass, Pine);
        if (captain == null) return;
        var keys = KeysFor(captain.Device);
        if (game.AllReady)
        {
            Prompt(keys.Confirm, $"P{captain.Number + 1} BEGIN", 92, 677);
            Prompt(InfoKey(captain.Device), "INFO", 416, 677);
        }
        else
        {
            Prompt(Glyph.Horizontal, "BROWSE", 53, 677);
            if (members.Any(s => !s.Ready && s.Character.IsUnlocked(game.Settings.Best)))
            {
                Prompt(keys.Confirm, "READY", 220, 677);
                Prompt(keys.Customize, "CUSTOMIZE", 527, 677);
            }
            if (members.Any(s => s.Character.IsUnlocked(game.Settings.Best)))
                Prompt(InfoKey(captain.Device), "INFO", 390, 677);
        }
        Prompt(keys.Setup, $"P{captain.Number + 1} SETUP / MENU", 747, 677);
        Prompt(keys.Back, captain.Inspecting ? "CLOSE" : captain.Ready ? "EDIT" : "TAVERN", 1040, 677);
    }

    private void Editor(Seat seat, int x, int y)
    {
        bool colours = seat.Panel == LobbyPanel.Colours;
        d.Text(colours ? "CUSTOMIZE" : "SIEGE SETUP", x, y + 11, 3, Gold, false, 210);
        int spacing = colours ? 26 : 20;
        d.Box(x - 4, y + 36 + seat.Row * spacing, 222, spacing - 1, 0x735427);
        if (colours)
        {
            d.Text("SKIN", x, y + 43, 2, Cream, false);
            d.Text("COAT", x, y + 69, 2, Cream, false);
            Palette(true, seat.Draft.Skin, x + 139, y + 50);
            Palette(false, seat.Draft.Coat, x + 139, y + 76);
            d.Text(seat.DraftProfile < 0 ? "< GUEST >" : $"< PROFILE {seat.DraftProfile + 1} >", x + 105, y + 95, 2);
        }
        else
        {
            d.Text($"< {game.Map} >", x + 105, y + 39, 2);
            d.Text(game.Relaxed ? "< RELAXED >" : "< STANDARD >", x + 105, y + 59, 2);
            d.Text("PASS CROWN", x + 105, y + 79, 2);
            d.Text("BACK TO MENU", x + 105, y + 99, 2);
        }
        var keys = KeysFor(seat.Device);
        Prompt(keys.Confirm, colours ? "DONE" : "OK", x + 12, y + 130);
        Icon(keys.Back, x + 116, y + 130);
        d.Text(colours ? "CANCEL" : "BACK", x + 176, y + 123, 2, Cream, max: 72);
    }

    private void Portrait(int index, int x, int y)
    {
        var recruit = Roster.All[index];
        var first = game.Team.Members.FirstOrDefault(s => s.RecruitIndex == index);
        bool locked = !recruit.IsUnlocked(game.Settings.Best);
        uint rim = first != null ? Seats[first.Number] : locked ? LockRim : Brass;
        uint fill = locked ? LockFill : first == null ? Pine : 0x38493b;
        d.Panel(x, y, 119, 79, rim, fill);
        Bust(RecruitArt.For(recruit.Talent), recruit.Look, x + 59, y + 73, 12);
        if (locked)
        {
            ShadeCard(x, y, 119, 79, .78f);
            Padlock(x + 95, y + 53, 1);
        }
        int slot = 0;
        foreach (var seat in game.Team.Members)
        {
            if (seat.RecruitIndex != index) continue;
            Badge(seat.Number, x + 6 + slot % 3 * 36, y + 6 + slot / 3 * 44);
            slot++;
        }
    }

    private void Badge(int number, int x, int y)
    {
        d.Box(x, y, 35, 23, Seats[number]);
        d.Text($"P{number + 1}", x + 17, y + 4, 2, Black);
    }

    private void CheckMark(int x, int y)
    {
        d.Oval(x, y, 15, 15, Lime);
        d.Line(x - 9, y, x - 2, y + 6, 5, Black);
        d.Line(x - 3, y + 6, x + 9, y - 7, 5, Black);
    }

    private void Crown(int x, int y)
    {
        d.Box(x - 10, y, 20, 5, Gold);
        for (int i = -1; i <= 1; i++) d.Line(x + i * 7, y, x + i * 10, y - 8, 5, Gold);
    }
}
