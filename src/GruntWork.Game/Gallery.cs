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
            int center = x + (width - 7) / 2;
            bool large = rows == 1;
            d.Panel(x, y, width - 7, height, Seats[seat.Number], Pine);
            var outfit = seat.Panel == LobbyPanel.Colours ? seat.Draft : seat.Look;
            var art = RecruitArt.For(seat.Character.Talent, seat.Number);
            bool solo = members.Count == 1;
            if (solo) Bust(art, outfit, center - 214, y + height - 7, 48);
            else Bust(art, outfit, center - 105, y + (large ? 180 : 144), large ? 25 : 21);
            Badge(seat.Number, x + 7, y + 7);
            if (seat == captain) Crown(x + 59, y + 20);
            if (seat.Panel != LobbyPanel.Browse) Editor(seat, center + (solo ? 50 : -25), y + (height - 151) / 2);
            else Details(seat, center, y, large, solo);
        }

        d.Panel(18, 390, 1244, 255, Gold, Pine);
        for (int i = 0; i < Roster.All.Length; i++)
            Portrait(i, 29 + i % Roster.Columns * 122, 396 + i / Roster.Columns * 82);

        d.Panel(18, 650, 1244, 56, Brass, Pine);
        if (captain == null) return;
        var keys = KeysFor(captain.Device);
        if (game.AllReady)
        {
            Prompt(keys.Confirm, $"P{captain.Number + 1} BEGIN", 285, 677);
            Prompt(keys.Setup, $"P{captain.Number + 1} SETUP / MENU", 550, 677);
            Prompt(keys.Back, "EDIT", 887, 677);
        }
        else
        {
            Icon(Glyph.Vertical, 85, 677);
            Prompt(Glyph.Horizontal, "BROWSE", 120, 677);
            Prompt(keys.Confirm, "READY", 318, 677);
            Prompt(keys.Customize, "CUSTOMIZE", 503, 677);
            Prompt(keys.Setup, $"P{captain.Number + 1} SETUP / MENU", 729, 677);
            Prompt(keys.Back, captain.Ready ? "EDIT" : "TAVERN", 1017, 677);
        }
    }

    private void Details(Seat seat, int center, int y, bool large, bool solo)
    {
        var recruit = seat.Character;
        bool locked = recruit.Wave > game.Settings.Best;
        bool drawback = recruit.Pace < 1 || recruit.Talent == Talent.Speedy;
        int x = center + (solo ? 160 : 79);
        d.Label(seat.Ready ? "READY" : "CHOOSING", x, y + 12, 2, seat.Ready ? Lime : Cream);
        d.Label(recruit.Name, x, y + (large ? 50 : 34), large ? 5 : 3, Cream, 210);
        d.Label(recruit.Talent.ToString(), x, y + (large ? 101 : 61), 3, Gold, 210);
        int axis = large && !solo ? center : x;
        if (large) d.Box(axis - 182, y + 182, 364, 3, Brass);
        int width = large ? 365 : 216;
        d.Label(recruit.Benefit, axis, y + (large ? 194 : 85), large ? 4 : 2, Lime, width);
        d.Label((drawback ? "- " : "") + recruit.Quirk, axis, y + (large ? 235 : 106),
            large ? 3 : 2, drawback ? Red : Cream, width);
        d.Label(locked ? $"BEAT WAVE {recruit.Wave}" : Description(recruit.Talent),
            axis, y + (large ? 271 : 126), 2, locked ? Gold : Teal, width);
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
        bool locked = recruit.Wave > game.Settings.Best;
        uint rim = first == null ? Brass : Seats[first.Number];
        d.Panel(x, y, 119, 79, rim, first == null ? Pine : 0x38493b);
        if (locked) d.Opacity = .83f;
        Bust(RecruitArt.For(recruit.Talent), recruit.Look, x + 59, y + 73, 12);
        d.Opacity = 1;
        if (locked)
        {
            d.Oval(x + 96, y + 54, 8, 9, Gold);
            d.Oval(x + 96, y + 54, 5, 6, Pine);
            d.Box(x + 86, y + 54, 20, 15, Gold);
            d.Box(x + 94, y + 58, 4, 7, Black);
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

    private static string Description(Talent talent) => talent switch
    {
        Talent.Steady => "GOOD AT ANY JOB",
        Talent.Cute => "RANDOM SUPPLIES",
        Talent.Speedy => "FAST ON LONG RUNS",
        Talent.Hauler or Talent.Courier or Talent.Foreman => "MAKE FEWER TRIPS",
        Talent.Medic or Talent.Mason => "FIX MORE PER KIT",
        Talent.Scout or Talent.Ranger => "REACH MORE DOCKS",
        Talent.Logger or Talent.Woodcutter => "CUT EXTRA TIMBER",
        Talent.Miner or Talent.Prospector or Talent.Smith or Talent.Armorer => "MINE EXTRA ORE",
        Talent.Chef or Talent.Brewer => "BURN MORE FOES",
        Talent.Sprinter => "RUN BACK FASTER",
        Talent.Sniper or Talent.Archer or Talent.Fletcher => "HIT AN EXTRA FOE",
        Talent.Porter or Talent.Coach or Talent.Captain => "THROW TWICE AS FAR",
        Talent.Furnace => "NO FORGE NEEDED",
        Talent.Lucky => "MORE LOGS OR ORE",
        Talent.Trapper or Talent.Guardian => "ADD GATE SPIKES",
        Talent.Royal => "STOCK THE RESERVE",
        _ => throw new ArgumentOutOfRangeException(nameof(talent))
    };
}
