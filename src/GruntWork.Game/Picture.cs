using GruntWork.Core;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private readonly Ink d;
    private readonly Session game;
    private readonly Texture2D backdrop, canyon, caravan, boar, keep, stations, workshop, docks, oilLift, tools, crew, outfits;
    private readonly Texture2D tavern, tavernPanels, tankard, frostfang, bogkeep, catapult;
    private readonly Texture2D tradeHall, tradeScenes, tradeDefense, tradeRibbons;
    private readonly Texture2D[] faces;
    private int time;
    private int Wave(int amplitude, int duration) => game.Settings.ReducedMotion ? 0 : (int)Math.Round(amplitude * Math.Sin(time / (double)duration));

    public Picture(Ink ink, Session session)
    {
        d = ink;
        game = session;
        backdrop = d.Load("cover");
        tavern = d.Load("tavern");
        tavernPanels = d.LoadSheet("tavern-panels");
        tradeHall = d.Load("trade-hall");
        tradeScenes = d.LoadSheet("trade-scenes");
        tradeDefense = d.LoadSheet("trade-defense");
        tradeRibbons = d.LoadSheet("trade-ribbons");
        tankard = d.LoadSheet("tankard");
        keep = d.Load("keep");
        frostfang = d.Load("frostfang");
        bogkeep = d.Load("bogkeep");
        stations = d.LoadSheet("stations");
        canyon = d.Load("pass");
        caravan = d.LoadSheet("expedition");
        boar = d.LoadSheet("boar");
        workshop = d.LoadSheet("workshop");
        docks = d.LoadSheet("docks");
        oilLift = d.LoadSheet("oil-lift");
        catapult = d.LoadSheet("catapult");
        tools = d.LoadSheet("tools");
        crew = d.LoadSheet("crew");
        outfits = Costumes.Create(d, crew);
        faces = Costumes.CreateFaces(d);
    }

    public void Draw(IReadOnlyList<Reading> readings, bool? steamSynced)
    {
        time++;
        if (game.Page == Page.Cards) d.Scene(tradeHall);
        else if (game.Page is not (Page.Yard or Page.Tavern)) d.Scene(backdrop);
        if (game.Page is not (Page.Title or Page.Yard or Page.Tavern or Page.Cards))
        {
            d.Opacity = game.Page == Page.Lobby ? .36f : .77f;
            d.Box(0, 0, 1280, 720, Black);
            d.Opacity = 1;
        }
        switch (game.Page)
        {
            case Page.Title:
                d.Text("GRUNT WORK", 640, 68, 11, 0xd3aa78, max: 670);
                d.Text("GRUNT WORK", 640, 64, 11, Black, max: 670);
                d.Text("KEEP THE WALL  /  FEED THE TOWERS", 640, 168, 3, Rust, max: 540);
                Menu(Session.Title, 203);
                d.Panel(227, 621, 826, 83);
                d.Text(game.TitleDescription, 640, 635, 2, Cream, max: 782);
                ConfirmPrompt("SELECT", 565, 677);
                string status = game.Preview ? "PREVIEW / NO SAVE" : game.Ranked ? "1 - 6 GRUNTS" : "CHEATS / UNRANKED";
                d.Text(status, 789, 669, 2, Gold);
                break;
            case Page.Achievements: MedalBoard(steamSynced); break;
            case Page.Tavern: Tavern(); break;
            case Page.Lobby: Lobby(); break;
            case Page.Check: Check(readings); break;
            case Page.Settings:
                var p = game.Settings;
                string Toggle(bool b) => b ? "ON" : "OFF";
                string shake = p.ShakeLevel switch { 0 => "OFF", 1 => "LOW", _ => "HIGH" };
                string[] values = [$"{p.Volume}", $"{p.MusicVolume}", Toggle(p.Quiet), Toggle(p.ReducedMotion), shake, $"{p.DeadZone}% ", Toggle(p.Windowed), ""];
                d.Label("SETTINGS", 640, 55, 7, Gold);
                Menu(Session.Options.Select((v, i) => v + " " + values[i]).ToArray(), 145);
                Prompt(Glyph.Horizontal, "CHANGE", 375);
                Prompt(KeysFor(game.Team.Captain?.Device ?? "WASD").Back, "BACK", 560);
                Icon(Glyph.Alt, 710, 668);
                d.Label("+", 735, 661, 2);
                Prompt(Glyph.Enter, "WINDOW", 760);
                break;
            case Page.Pause:
                if (game.InspectingBuild is Seat owner && game.World is Siege paused)
                {
                    BuildSheet(paused, owner);
                    break;
                }
                d.Label("ON BREAK", 640, 80, 8, Gold);
                Guide();
                if (game.Leaving is Seat seatLeaving)
                {
                    var keys = KeysFor(seatLeaving.Device);
                    d.Panel(399, 188, 482, 380);
                    d.Label($"PLAYER {seatLeaving.Number + 1} - DROP OUT?", 640, 232, 4, Gold, 440);
                    d.Label("YOUR UPGRADES WILL BE LOST", 640, 327, 2, Cream);
                    d.Label("CARGO GOES TO RESERVE", 640, 364, 2, Cream);
                    Prompt(keys.Confirm, "DROP OUT", 490, 474);
                    Prompt(keys.Back, "CANCEL", 704, 474);
                    break;
                }
                Menu(Session.Pause, 188);
                if (game.CanDropOut)
                {
                    int x = 640 - game.Team.Members.Count * 48;
                    d.Label("DROP OUT", x - 6, 601, 2, Gold);
                    foreach (var member in game.Team.Members)
                    {
                        d.Mark(member.Number, x + 75, 608);
                        Icon(KeysFor(member.Device).Setup, x + 112, 608);
                        x += 96;
                    }
                }
                Prompt(InfoKey(game.Team.Captain?.Device), "MY BUILD", 224);
                d.Label($"CAPTAIN  {game.Team.Captain?.Number + 1}", 535, 661, 2, Gold);
                Icon(Glyph.Esc, 660, 668);
                Prompt(KeysFor(game.Team.Captain?.Device).Back, "RESUME", 704);
                break;
            case Page.Recovery:
                d.Label("GRUNT MISSING", 640, 106, 7, Gold);
                foreach (var seat in game.Missing)
                {
                    int x = 165 + seat.Number * 190;
                    d.Mark(seat.Number, x, 280);
                    DrawRecruit(seat, x, 435, 15);
                }
                Prompt(Glyph.Horizontal, $"SEAT {game.Missing[game.Cursor].Number + 1}", 436, 520);
                ConfirmPrompt("RECLAIM", 770, 520);
                Prompt(KeysFor(game.Team.Captain?.Device).Start, "CONTINUE WITH FEWER", 515);
                break;
            case Page.Yard when game.World is Siege siege:
                Yard(siege);
                break;
            case Page.Cards when game.World is Siege world:
                Choices(world);
                break;
            case Page.Results when game.World is Siege result:
                Celebrate(result);
                break;
        }
        DrawMedalToast();
    }

    private void Guide()
    {
        d.Panel(45, 188, 309, 380);
        d.Text("WORKSHOP", 200, 202, 4, Gold);
        for (int i = 0; i < Siege.Recipes.Length; i++)
        {
            var r = Siege.Recipes[i];
            int y = 265 + i * 55;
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
        d.Text("ARROWS > RUNNERS", 200, 463, 2);
        d.Text("OIL > HORDES", 200, 486, 2);
        d.Text("ORE > CATAPULT > ARMOUR", 200, 509, 2, Gold, max: 269);
        d.Text("EXTRA STOCK EARNS XP", 200, 536, 2, Teal, max: 266);
        d.Panel(926, 188, 309, 380);
        ConfirmPrompt("THROW", 1080, 225);
        string[] lines = ["STOP TO TAKE", "WALK TO DROP", "AUTO CRAFT", "STOP TO SWAP", "WELL > FIRE", "STOP TO FIX"];
        for (int i = 0; i < lines.Length; i++)
        {
            int y = 278 + i * 51;
            if (i == 4) WaterPail(967, y);
            else if (i == 5) KitMarker(967, y);
            else if (i == 2) d.Sprite(workshop, Hammer, 967, y, 36, 39);
            else d.Sprite(docks, i == 1 ? Bin : Pallet, 967, y, 52, 35);
            d.Text(lines[i], 1106, y - 10, 3, Cream, true, 211);
        }
    }

    private void Footer(string value) => d.Label(value, 640, 656, 3, Cream, 1160);
    private void Menu(string[] rows, int top)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            bool chosen = i == game.Cursor;
            int y = top + (game.Page switch { Page.Title => 59, Page.Settings => 61, _ => 65 }) * i;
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
            var keys = KeysFor(raw.Id);
            void Indicator(Glyph key, int offsetX, bool pressed)
            {
                d.Opacity = pressed ? 1 : .4f;
                Icon(key, x + offsetX, y + 24);
                d.Opacity = 1;
            }
            Indicator(keys.Confirm, 400, raw.A);
            Indicator(keys.Back, 445, raw.B);
            Indicator(keys.Start, 490, raw.Start);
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
        ConfirmPrompt("JOIN", 390, 658);
        d.Label("RB / F2   JOIN WITH PHONE", 174, 649, 2, Teal, 275);
        Prompt(KeysFor(game.Team.Captain?.Device ?? "WASD").Back, "LEAVE / BACK", 530, 658);
        Prompt(KeysFor(game.Team.Captain?.Device ?? "WASD").Start, "CLEAR + EXIT", 800, 658);
    }
}
