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
            bool editing = seat.Panel != LobbyPanel.Browse;
            if (editing || !seat.Inspecting || solo)
            {
                int portrait = solo ? x + 167 : center - 105;
                Bust(art, outfit, portrait, y + (solo ? height - 7 : large ? 174 : 144), solo ? 46 : large ? 25 : 21);
            }
            Badge(seat.Number, x + 10, y + 10);
            if (seat == captain) Crown(x + 65, y + 24);
            if (editing) Editor(seat, center + (solo ? 50 : -25), y + (height - 151) / 2);
            else Details(seat, x, y, width - 7, large, solo);
        }

        d.Panel(18, 390, 1244, 255, Gold, Pine);
        for (int i = 0; i < Roster.All.Length; i++)
            Portrait(i, 29 + i % Roster.Columns * 122, 396 + i / Roster.Columns * 82);

        d.Panel(18, 650, 1244, 56, Brass, Pine);
        if (captain == null) return;
        var keys = KeysFor(captain.Device);
        Prompt(Glyph.Horizontal, "BROWSE", 53, 677);
        Prompt(keys.Confirm, game.AllReady ? $"P{captain.Number + 1} BEGIN" : "READY", 220, 677);
        Prompt(InfoKey(captain.Device), "INFO", 390, 677);
        Prompt(keys.Customize, "CUSTOMIZE", 527, 677);
        Prompt(keys.Setup, $"P{captain.Number + 1} SETUP / MENU", 747, 677);
        Prompt(keys.Back, captain.Inspecting ? "CLOSE" : captain.Ready ? "EDIT" : "TAVERN", 1040, 677);
    }

    private void Details(Seat seat, int x, int y, int width, bool large, bool solo)
    {
        var recruit = seat.Character;
        bool locked = recruit.Wave > game.Settings.Best;
        string status = locked ? $"BEAT WAVE {recruit.Wave}" : seat.Ready ? "READY" : "CHOOSING";
        string startingTrait = recruit.Specialty is Perk id ? "STARTS WITH " + Catalog.Get(id).Name : "STARTING TRAIT";
        uint drawback = recruit.Pace < 1 || recruit.Talent == Talent.Speedy ? Red : Cream;
        int center = x + width / 2;
        if (solo)
        {
            d.Box(x + 318, y + 22, 2, 261, Brass);
            d.Text(startingTrait, x + 350, y + 28, 3, Teal, false, 485);
            d.Text(recruit.Name, x + 350, y + 67, 8, Cream, false, 470);
            if (seat.Inspecting) Paragraph(recruit.Detail, x + 350, y + 134, 481, 3, 4);
            else
            {
                d.Text(recruit.Benefit, x + 350, y + 154, 4, Lime, false, 465);
                d.Text(Description(recruit.Talent), x + 350, y + 202, 3, Cream, false, 465);
            }
            string note = recruit.Pace == 1 && recruit.Specialty is Perk skill
                ? $"+1 {Catalog.Get(skill).Trade} SKILL" : recruit.Quirk;
            d.Text(note, x + 350, y + 257, 2, drawback, false, 260);
            d.Text(status, x + 742, y + 257, 2, locked ? Gold : Teal);
            TradeOverview(x + 856, y + 20);
            return;
        }

        int axis = center + 79;
        d.Text(status, axis, y + 13, 2, locked ? Gold : Teal, max: 155);
        Icon(InfoKey(seat.Device), x + width - 27, y + 24);
        if (seat.Inspecting)
        {
            d.Text(recruit.Name + " / " + startingTrait, center, y + 39, 3, Teal, max: width - 38);
            Paragraph(recruit.Detail, x + 21, y + 69, width - 42, 2, large ? 7 : 3);
            d.Text(recruit.Quirk + "  /  ALL TRADES OPEN", center, y + (large ? 253 : 128), 2, Gold, max: width - 35);
            return;
        }
        d.Label(recruit.Name, axis, y + (large ? 47 : 35), large ? 5 : 3, Cream, 210);
        d.Text("STARTING TRAIT", axis, y + (large ? 102 : 61), large ? 3 : 2, Teal, max: 210);
        int u = large ? center : axis;
        if (large) d.Box(u - 175, y + 178, 350, 2, Teal);
        int span = large ? 365 : 216;
        d.Text(recruit.Benefit, u, y + (large ? 196 : 83), large ? 4 : 2, Lime, max: span);
        d.Text(recruit.Quirk, u, y + (large ? 239 : 104), large ? 3 : 2, drawback, max: span);
        d.Text("ALL TRADES OPEN", u, y + (large ? 274 : 125), 2, Gold, max: span);
    }

    private void TradeOverview(int x, int y)
    {
        d.Panel(x, y, 365, 266, Brass, 0x1a3530);
        d.Label("ALL TRADES OPEN", x + 182, y + 23, 3, Gold);
        for (int i = 0; i < Catalog.Trades.Length; i++)
        {
            var trade = Catalog.Trades[i];
            int left = x + 24 + i % 2 * 162;
            int top = y + 75 + i / 2 * 38;
            d.Oval(left, top + 7, 5, 5, TradeInk(trade));
            d.Text(trade.ToString(), left + 13, top, 2, TradeInk(trade), false, 136);
        }
        d.Box(x + 24, y + 188, 317, 2, Brass);
        d.Text("MIX SKILLS AS YOU LEVEL UP", x + 182, y + 205, 2, Cream, max: 320);
        d.Text($"MASTER UP TO {Catalog.MasteryLimit} TRADES", x + 182, y + 231, 2, Gold);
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
        Talent.Porter or Talent.Captain => "THROW TO ALLIES OR BINS",
        Talent.Coach => "CHARGE A RALLY FASTER",
        Talent.Furnace => "NO FORGE NEEDED",
        Talent.Lucky => "MORE LOGS OR ORE",
        Talent.Trapper or Talent.Guardian => "ADD GATE SPIKES",
        Talent.Royal => "STOCK THE RESERVE",
        _ => throw new ArgumentOutOfRangeException(nameof(talent))
    };
}
