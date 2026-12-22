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
        d.Text("CHOOSE YOUR ORC", 46, 29, 4, Gold, false);
        d.Label("RB / F2   JOIN WITH PHONE", 432, 36, 2, Teal, 212);
        d.Text($"{game.Mode}  /  {game.Map}  /  {(game.Relaxed ? "RELAXED" : "STANDARD")}",
            748, 36, 2, Cream, max: 390);
        CheckMark(1040, 45);
        d.Text($"{members.Count(s => s.Ready)}/6 READY", 1146, 34, 3);

        for (int n = 0; n < 6; n++)
        {
            int x = 18 + n % 3 * 417, y = 79 + n / 3 * 157;
            var seat = members.FirstOrDefault(s => s.Number == n);
            bool editing = seat != null && seat.Panel != LobbyPanel.Browse;
            d.Panel(x, y, 410, 153, editing ? Seats[n] : Gold, Pine);
            d.Box(x + 6, y + 9, 7, 135, Seats[n]);
            if (seat == null)
            {
                d.Label("+", x + 205, y + 37, 4, Brass);
                ConfirmPrompt("JOIN", x + 221, y + 100);
            }
            else
            {
                var outfit = seat.Panel == LobbyPanel.Colours ? seat.Draft : seat.Look;
                Orc(outfit, x + 94, y + 199, 23, cropBottom: y + 146);
                if (editing) Editor(seat, x + 176, y);
                else Details(seat, x + 176, y);
            }
            Badge(n, x + 7, y + 7);
            if (seat != null && seat == captain) Crown(x + 31, y + 46);
        }

        d.Panel(18, 397, 1244, 248, Gold, Pine);
        for (int i = 0; i < Roster.All.Length; i++)
            Portrait(i, 29 + i % Roster.Columns * 122, 407 + i / Roster.Columns * 115);

        d.Panel(18, 650, 1244, 56, Brass, Pine);
        var keys = KeysFor(captain?.Device ?? "WASD");
        if (captain == null)
        {
            ConfirmPrompt("JOIN", 560, 677);
            Prompt(Glyph.Esc, "TITLE", 760, 677);
        }
        else if (game.AllReady)
        {
            Prompt(keys.Confirm, $"P{captain.Number + 1} BEGIN", 450, 677);
            Prompt(keys.Back, "EDIT", 730, 677);
        }
        else
        {
            Icon(Glyph.Vertical, 85, 677);
            Prompt(Glyph.Horizontal, "BROWSE", 120, 677);
            Prompt(keys.Confirm, "READY", 318, 677);
            Prompt(keys.Customize, "CUSTOMIZE", 503, 677);
            Prompt(keys.Setup, $"P{captain.Number + 1} SETUP", 759, 677);
            Prompt(keys.Back, "BACK", 1017, 677);
        }
    }

    private void Details(Seat seat, int x, int y)
    {
        var recruit = seat.Character;
        d.Text(recruit.Name, x, y + 13, 4, Cream, false, 177);
        if (seat.Ready) CheckMark(x + 204, y + 29);
        else if (recruit.Wave <= game.Settings.Best) Icon(KeysFor(seat.Device).Customize, x + 204, y + 29);
        d.Text(recruit.Talent.ToString(), x, y + 48, 3, Gold, false, 211);
        d.Text(recruit.Benefit, x, y + 75, 3, Teal, false, 214);
        d.Text(recruit.Quirk, x, y + 102, 2, Cream, false, 214);
        bool locked = recruit.Wave > game.Settings.Best;
        d.Text(locked ? $"BEAT WAVE {recruit.Wave}" : Description(recruit.Talent),
            x, y + 123, 2, locked ? Gold : Cream, false, 216);
    }

    private void Editor(Seat seat, int x, int y)
    {
        bool colours = seat.Panel == LobbyPanel.Colours;
        d.Text(colours ? "CUSTOMIZE" : "SIEGE SETUP", x, y + 11, 3, Gold, false, 210);
        d.Box(x - 4, y + 38 + seat.Row * 26, 222, 25, 0x735427);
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
            d.Text($"< {game.Map} >", x + 105, y + 43, 2);
            d.Text(game.Relaxed ? "< RELAXED >" : "< STANDARD >", x + 105, y + 69, 2);
            d.Text("PASS CROWN", x + 105, y + 95, 2);
        }
        var keys = KeysFor(seat.Device);
        Prompt(keys.Confirm, !colours && seat.Row == 2 ? "PASS" : "DONE", x + 12, y + 130);
        Icon(keys.Back, x + 116, y + 130);
        d.Text(colours ? "CANCEL" : "BACK", x + 176, y + 123, 2, Cream, max: 72);
    }

    private void Portrait(int index, int x, int y)
    {
        var recruit = Roster.All[index];
        var first = game.Team.Members.FirstOrDefault(s => s.RecruitIndex == index);
        bool locked = recruit.Wave > game.Settings.Best;
        uint rim = first == null ? Brass : Seats[first.Number];
        d.Panel(x, y, 119, 112, rim, first == null ? Pine : 0x38493b);
        if (locked) d.Opacity = .38f;
        Orc(recruit.Look, x + 59, y + 151, 17, cropBottom: y + 105);
        d.Opacity = 1;
        if (locked)
        {
            d.Oval(x + 96, y + 83, 8, 9, Gold);
            d.Oval(x + 96, y + 83, 5, 6, Pine);
            d.Box(x + 86, y + 83, 20, 15, Gold);
            d.Box(x + 94, y + 87, 4, 7, Black);
        }
        int slot = 0;
        foreach (var seat in game.Team.Members)
        {
            if (seat.RecruitIndex != index) continue;
            Badge(seat.Number, x + 6 + slot % 3 * 36, y + 6 + slot / 3 * 77);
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

    private static string Description(Talent talent) => talent switch
    {
        Talent.Steady => "GOOD AT ANY JOB",
        Talent.Cute => "RANDOM SUPPLIES",
        Talent.Speedy => "FAST ON LONG RUNS",
        Talent.Hauler => "MAKE FEWER TRIPS",
        Talent.Smith => "SMELT ORE FASTER",
        Talent.Medic => "FIX MORE PER KIT",
        Talent.Scout => "REACH MORE DOCKS",
        Talent.Logger => "CUT EXTRA TIMBER",
        Talent.Miner => "MINE EXTRA ORE",
        Talent.Chef => "BURN MORE FOES",
        Talent.Fletcher => "CRAFT MORE ARROWS",
        Talent.Sprinter => "RUN BACK FASTER",
        Talent.Sniper => "HIT AN EXTRA FOE",
        Talent.Foreman => "CRAFT FASTER",
        Talent.Porter => "THROW TWICE AS FAR",
        Talent.Furnace => "NO FORGE NEEDED",
        Talent.Lucky => "MORE LOGS OR ORE",
        Talent.Coach => "BOOST TEAMMATES",
        Talent.Trapper => "ADD GATE SPIKES",
        Talent.Royal => "STOCK THE RESERVE",
        _ => throw new ArgumentOutOfRangeException(nameof(talent))
    };
}
