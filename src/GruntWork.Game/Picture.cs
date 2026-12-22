using GruntWork.Core;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private readonly Ink d;
    private readonly Session game;
    private readonly Texture2D backdrop, terrain, workshop, tools, crew, outfits;
    private int time;
    private int Wave(int amplitude, int duration) => game.Settings.ReducedMotion ? 0 : (int)Math.Round(amplitude * Math.Sin(time / (double)duration));

    public Picture(Ink ink, Session session)
    {
        d = ink;
        game = session;
        backdrop = d.Load("cover");
        terrain = d.Load("courtyard");
        workshop = d.LoadSheet("workshop");
        tools = d.LoadSheet("tools");
        crew = d.LoadSheet("crew");
        outfits = Costumes.Create(d, crew);
    }

    public void Draw(IReadOnlyList<Reading> readings)
    {
        time++;
        if (game.Page != Page.Yard) d.Scene(backdrop);
        if (game.Page is not (Page.Title or Page.Yard))
        {
            d.Opacity = .77f;
            d.Box(0, 0, 1280, 720, Black);
            d.Opacity = 1;
        }
        switch (game.Page)
        {
            case Page.Title:
                d.Text("GRUNT WORK", 640, 68, 11, 0xd3aa78, max: 670);
                d.Text("GRUNT WORK", 640, 64, 11, Black, max: 670);
                d.Text("KEEP THE WALL  /  FEED THE TOWERS", 640, 168, 3, Rust, max: 540);
                Menu(Session.Title, 224);
                d.Panel(349, 635, 582, 54);
                d.Text("SELECT    A  /  SPACE  /  ENTER     1 - 6 GRUNTS", 640, 651, max: 548);
                break;
            case Page.Lobby: Lobby(); break;
            case Page.Check: Check(readings); break;
            case Page.Settings:
                var p = game.Settings;
                string Toggle(bool b) => b ? "ON" : "OFF";
                string[] values = [$"{p.Volume}", Toggle(p.Quiet), Toggle(p.ReducedMotion), Toggle(p.Shake), $"{p.DeadZone}% ", Toggle(p.Windowed), ""];
                d.Label("SETTINGS", 640, 55, 7, Gold);
                Menu(Session.Options.Select((v, i) => v + " " + values[i]).ToArray(), 145);
                Footer("< >  CHANGE     B  BACK     ALT + ENTER  WINDOW");
                break;
            case Page.Pause:
                d.Label("ON BREAK", 640, 80, 8, Gold);
                Menu(Session.Pause, 188);
                Guide();
                Footer($"CAPTAIN  {game.Team.Captain?.Number + 1}     ESC / B  RESUME");
                break;
            case Page.Recovery:
                d.Label("GRUNT MISSING", 640, 106, 7, Gold);
                foreach (var seat in game.Missing)
                {
                    int x = 165 + seat.Number * 190;
                    d.Mark(seat.Number, x, 280);
                    Orc(seat.Look, x, 435, 15);
                }
                d.Label($"< >  SEAT {game.Missing[game.Cursor].Number + 1}     A  RECLAIM", 640, 510, 4);
                Footer("JOINED PLAYER START  /  CONTINUE WITH FEWER");
                break;
            case Page.Yard when game.World is Siege siege:
                Yard(siege);
                break;
            case Page.Cards or Page.Vote when game.World is Siege world:
                Choices(world);
                break;
            case Page.Results when game.World is Siege result:
                Celebrate(result);
                break;
        }
    }

    private void Guide()
    {
        d.Panel(45, 188, 309, 380);
        d.Text("WORKSHOP", 200, 215, 4, Gold);
        for (int i = 0; i < Siege.Recipes.Length; i++)
        {
            var r = Siege.Recipes[i];
            int y = 303 + i * 70;
            if (r.Second == Item.None) Goods(r.First, 149, y, 19);
            else
            {
                Goods(r.First, 98, y, 18);
                d.Text("+", 141, y - 10);
                Goods(r.Second, 179, y, 18);
            }
            d.Text(">", 228, y - 10, 3, Gold);
            Goods(r.Product, 283, y, 20);
        }
        d.Panel(926, 188, 309, 380);
        d.Text("THROW   A / SPACE / ENTER / U", 1080, 215, 3, Gold, max: 277);
        string[] lines = ["STOP TO TAKE", "WALK TO DROP", "STAND TO WORK", "RETURN GOODS"];
        uint[] tones = [Teal, Gold, 0xc2afe5, Muted];
        for (int i = 0; i < 4; i++)
        {
            int y = 299 + i * 70;
            if (i == 2) WorkSymbol(967, y);
            else
            {
                d.Oval(967, y, 22, 16, tones[i]);
                d.Oval(967, y, 18, 12, Black);
                if (i == 3) d.Text("<", 967, y - 7, 2, Muted);
                else Chevron(967, y, i == 0);
            }
            d.Text(lines[i], 1106, y - 10, 3, Cream, true, 211);
        }
    }

    private void Footer(string value) => d.Label(value, 640, 656, 3, Cream, 1160);
    private void Menu(string[] rows, int top)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            bool chosen = i == game.Cursor;
            int y = top + 65 * i;
            int half = game.Page == Page.Title ? 201 : 241;
            d.Panel(640 - half, y, 2 * half, 53, chosen ? Gold : Brass, chosen ? Rust : Slate);
            if (chosen)
            {
                d.Text(">", 668 - half, y + 15, 3, Gold);
                d.Text("<", 612 + half, y + 15, 3, Gold);
            }
            d.Text(rows[i], 640, y + 15, 3, chosen ? Cream : 0xeee2c9, max: half * 2 - 88);
        }
    }
    private static (string Confirm, string Back, string Start) LobbyKeys(string? device) => device switch
    {
        "WASD" => ("SPACE", "Q", "LSHIFT"),
        "ARROWS" => ("ENTER", "RSHIFT", "BACKSPACE"),
        "IJKL" => ("U", "O", "P"),
        _ => ("A", "B", "START")
    };

    private void Keycap(string key, int x, int y)
    {
        int w = Math.Max(30, 10 * key.Length + 12);
        d.Box(x - w / 2, y - 3, w, 25, Black);
        d.Box(x - w / 2, y - 5, w, 24, Cream);
        d.Text(key, x, y, 2, Black, max: w - 6);
    }

    private void Lobby()
    {
        if (game.Browsing is Seat seat) { Gallery(seat); return; }
        string mode = game.Mode == Mode.Practice ? "PRACTICE" : game.Mode + " SIEGE";
        int unlocked = Roster.All.Count(r => r.Wave <= game.Settings.Best);
        d.Label($"{mode}  /  CREW   {unlocked} OF {Roster.All.Length}", 640, 38, 5, Gold);
        d.Panel(228, 90, 824, 42);
        d.Text("JOIN", 284, 104, 2, Gold);
        Keycap("SPACE", 365, 104);
        d.Text("WASD", 443, 104, 2);
        Keycap("ENTER", 538, 104);
        d.Text("ARROWS", 628, 104, 2);
        Keycap("U", 723, 104);
        d.Text("IJKL", 780, 104, 2);
        Keycap("A", 874, 104);
        d.Text("GAMEPAD", 963, 104, 2);
        for (int n = 0; n < 6; n++)
        {
            int x = 160 + 192 * n;
            var s = game.Team.Members.FirstOrDefault(s => s.Number == n);
            d.Panel(x - 90, 161, 180, 478, s == null ? Brass : Seats[n]);
            d.Mark(n, x, 190);
            if (s == null)
            {
                d.Text("+", x, 348, 4, Brass);
                d.Text("OPEN", x, 395, 2, Muted);
                continue;
            }
            var recruit = s.Character;
            bool locked = recruit.Wave > game.Settings.Best;
            d.Text($"{s.RecruitIndex + 1}/{Roster.All.Length}", x + 53, 183, 2, Muted);
            Orc(s.Look, x, 301, recruit.Talent == Talent.Cute ? 9 : 11, Wave(2, 9 + n));
            d.Text(recruit.Benefit, x, 312, 2, Teal, max: 158);
            d.Text(recruit.Quirk, x, 334, 2, Cream, max: 158);
            var keys = LobbyKeys(s.Device);
            string device = keys.Confirm == "A" ? "GAMEPAD" : s.Device ?? "GAMEPAD";
            d.Text(locked ? $"BEAT WAVE {recruit.Wave}" : device, x, 356, 2, locked ? Red : Gold);
            bool captain = s == game.Team.Captain;
            if (captain) d.Label("CAPTAIN", x, 143, 2, Gold);
            if (s.Ready)
            {
                d.Text(recruit.Name, x, 400, 3);
                d.Box(x - 78, 452, 156, 44, Teal);
                d.Text("READY", x, 463, 3, Black);
                Keycap(keys.Back, x - 33, 538);
                d.Text("EDIT", x + 40, 538, 2);
                continue;
            }

            string[] rows = [$"< {recruit.Name} >", s.Profile < 0 ? "GUEST" : $"ORC {s.Profile + 1}",
                $"SKIN    {s.Look.Skin + 1}", $"COAT    {s.Look.Coat + 1}", "READY",
                game.Map.ToString().ToUpperInvariant(), game.Relaxed ? "RELAXED" : "STANDARD", "PASS CROWN"];
            for (int i = 0; i < (captain ? rows.Length : 5); i++)
            {
                int y = 385 + 26 * i;
                bool focus = i == s.Row;
                if (focus || i == 4)
                    d.Box(x - 80, y - 5, 160, 24, focus ? Seats[n] : locked ? Muted : Teal);
                if (i == 4)
                {
                    Keycap(keys.Start, x - 27, y);
                    d.Text(locked ? "LOCK" : "READY", x + 51, y, 2, Black, max: 53);
                }
                else d.Text(rows[i], x, y, 2, focus ? Black : Cream, max: 150);
            }
            Keycap(keys.Back, x - 35, 606);
            d.Text("LEAVE", x + 40, 606, 2, Muted);
        }
        if (game.AllReady)
        {
            d.Panel(480, 652, 320, 50, Gold);
            Keycap(LobbyKeys(game.Team.Captain?.Device).Confirm, 540, 670);
            d.Text("BEGIN", 678, 666, 3, Gold);
        }
        else if (game.Team.Captain == null) d.Label("ESC   TITLE", 640, 670, 2);
        else d.Label("UP / DOWN   SELECT      LEFT / RIGHT   CHANGE      CONFIRM NAME   VIEW CREW", 640, 670, 2);
    }

    private void Check(IReadOnlyList<Reading> readings)
    {
        d.Label($"CONTROLLER CHECK   /   LIMIT {GamePad.MaximumGamePadCount}", 640, 38, 4, Gold);
        for (int i = 0; i < readings.Count; i++)
        {
            var raw = readings[i];
            int offset = readings.Count <= 10 ? 0 : time / 180 * 10 % readings.Count;
            int slot = (i + readings.Count - offset) % readings.Count;
            if (slot >= 10) continue;
            int x = 55 + slot % 2 * 590, y = 90 + slot / 2 * 52;
            d.Panel(x, y, 575, 48);
            d.Oval(x + 34, y + 24, 19, 19, Black);
            d.Oval(x + 34 + (int)(raw.Stick.X * 13), y + 24 + (int)(raw.Stick.Y * 13), 6, 6, Teal);
            d.Text(raw.Name, x + 66, y + 16, 2, Cream, false, 306);
            d.Text($"{(raw.A ? "A" : "-")} {(raw.B ? "B" : "-")} {(raw.Start ? "START" : "-")}", x + 445, y + 16, 2, Gold);
            if (game.Team.Find(raw.Id) is Seat seat) d.Mark(seat.Number, x + 540, y + 24);
        }
        for (int i = 0; i < 6; i++)
        {
            int x = 161 + i * 191;
            d.Panel(x - 60, 354, 120, 46);
            d.Mark(i, x - 34, 378);
            d.Label($"P{i + 1}", x + 9, 369, 3, game.Team.Members.Any(s => s.Number == i) ? Seats[i] : Muted);
        }
        foreach (var seat in game.Team.Members) Player(seat);
        d.Label("WASD   F / G / T      ARROWS   ENTER / R SHIFT / BACKSPACE", 640, 611, 3, Gold);
        Footer("A  JOIN    B  LEAVE / BACK    START  CLEAR + EXIT");
    }
}
