using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static int Baseline(bool vote, int i) => vote ? (Fortress)i switch
    {
        Fortress.Gate => 160,
        Fortress.Magazine => 24,
        Fortress.Gears => 100,
        _ => 0
    } : (Perk)i switch
    {
        Perk.Back or Perk.Stitch => 2,
        Perk.Boots => 100,
        Perk.Vein or Perk.Lumber => 1,
        Perk.Reach => 46,
        Perk.Hands or Perk.Bellows => 300,
        Perk.Patch => 30,
        Perk.Fire => 36,
        _ => 0
    };
    private void Badge(bool vote, int index, int x, int y)
    {
        d.Oval(x, y, 30, 30, Black);
        var item = vote ? (Fortress)index switch
        {
            Fortress.Gate => Item.Kit,
            Fortress.Magazine => Item.Arrows,
            Fortress.Chute => Item.Ore,
            _ => Item.Iron
        } : (Perk)index switch
        {
            Perk.Lumber => Item.Log,
            Perk.Vein => Item.Ore,
            Perk.Fire => Item.Oil,
            Perk.Smelt => Item.Ore,
            Perk.Thorns => Item.Kit,
            Perk.Luck => Item.Log,
            Perk.Patch => Item.Kit,
            Perk.Heads or Perk.Stitch => Item.Arrows,
            Perk.Bellows => Item.Iron,
            _ => Item.None
        };
        if (item != Item.None) Goods(item, x, y, 19);
        else
        {
            var symbol = (Perk)index switch
            {
                Perk.Boots or Perk.Sprint => Boots,
                Perk.Back => Backpack,
                _ => Fist
            };
            d.Sprite(tools, symbol, x, y, 43, 46);
            if ((Perk)index == Perk.Sprint) Flame(x + 12, y - 9, 11);
            if ((Perk)index == Perk.Reach) d.Label(">", x + 19, y - 10, 3, Gold);
        }
    }

    private void Choices(Siege world)
    {
        bool vote = game.Page == Page.Vote;
        if (vote) d.Label("FORTRESS VOTE", 640, 29, 5, Gold);
        else Payday(40, 1200 - game.ChoiceTicks);
        d.Panel(42, 78, 1196, 68);
        d.Text($"NEXT  {world.Wave + 1}", 134, 102, 3);
        var next = Catalog.Waves[world.Wave];
        int slot = 0;
        foreach (var c in next.Pack.Distinct())
        {
            int x = 274 + slot++ * 91;
            var type = Catalog.Unit(c);
            ThreatIcon(type, x, 104);
            d.Text(type.ToString(), x, 122, 2);
        }
        if (next.Boss is Foe boss) d.Text("! " + boss, 755, 101, 3, Red);
        d.Text($"{(game.ChoiceTicks + 59) / 60} SEC", 1124, 101, 3, Gold);
        string advice = next.Pack.Contains('D') ? "WORK TO UNJAM" : next.Pack.Contains('S') ? "BANK OIL" : next.Pack.Contains('H') ? "LOAD BOTH TOWERS" : "STOCK ARROWS";
        d.Text(advice, 931, 102, 2, Teal, max: 165);
        int count = world.Crew.Count;
        int cols = Math.Min(3, count);
        int width = 1194 / cols;
        for (int pos = 0; pos < count; pos++)
        {
            var w = world.Crew[pos];
            int n = w.Seat.Number, x = 43 + pos % cols * width, y = 159 + pos / cols * 241 + (count <= 3 ? 85 : 0);
            uint color = Seats[n];
            game.Hands.TryGetValue(n, out var hand);
            bool locked = hand == null || hand.Locked;
            d.Panel(x, y, width - 10, 229, locked ? Teal : color, 0x232b29);
            d.Mark(n, x + 28, y + 23);
            d.Text($"P{n + 1}", x + 70, y + 14, 3, color);
            if (w.Seat == game.Team.Captain) d.Text("CAPTAIN", x + 155, y + 17, 2, Gold);
            if (locked) d.Text("READY", x + width - 105, y + 14, 3, Teal);
            else Icon(KeysFor(w.Seat.Device).Confirm, x + width - 105, y + 24);
            if (hand == null) { Orc(w.Seat.Look, x + width / 2, y + 190, 15); continue; }
            int cw = (width - 28) / 3;
            for (int j = 0; j < 3; j++)
            {
                int i = hand.Options[j], u = x + 9 + cw * j + cw / 2;
                var upgrade = vote ? Catalog.Forts[i] : Catalog.Perks[i];
                int level = vote ? world.Improvements[i] : w.Level((Perk)i);
                int before = Baseline(vote, i) + level * upgrade.Step;
                bool active = hand.Cursor == j;
                d.Panel(u - cw / 2, y + 43, cw - 2, 173, active ? Cream : Slate, active ? color : 0x404b47);
                Badge(vote, i, u, y + 82);
                uint ink = active ? Black : Cream;
                var words = upgrade.Name.Split(' ');
                for (int k = 0; k < words.Length; k++) d.Text(words[k], u, y + 117 + 17 * k, 2, ink, true, cw - 23);
                d.Text(upgrade.Benefit, u, y + 158, 2, ink, true, cw - 23);
                string detail = !vote ? (Perk)i switch
                {
                    Perk.Toss => "DOUBLE", Perk.Smelt => "5 SEC", Perk.Luck => "1 IN 3",
                    Perk.Rally => "+50%", Perk.Thorns => "3 HITS", _ => ""
                } : "";
                d.Text(detail.Length > 0 ? detail : $"{before}>{before + upgrade.Step}", u, y + 181, 3, active ? Black : Gold, true, cw - 23);
                if (vote && active) d.Mark(n, u + 32, y + 66, 10);
            }
        }
        Prompt(Glyph.Horizontal, "PICK", 300);
        ConfirmPrompt("LOCK OR JOIN", 610, 668);
        Prompt(Glyph.Esc, "PAUSE", 912);
    }

    private void Celebrate(Siege result)
    {
        bool win = result.Health > 0;
        if (win)
            for (int i = 0; i < 92; i++) d.Box(45 + i * 181 % 1190, game.Settings.ReducedMotion ? i * 79 % 640 : (time * 2 + i * 79) % 660, 7, 12, Seats[i % 6]);
        d.Label(win ? "WALL HELD!" : "DOOR FOR SALE", 640, 42, 7, Gold);
        string verdict = win ? "THE ARCHERS TAKE ALL THE CREDIT" : $"WAVE {result.Wave}  /  SLIGHTLY USED. ONE CAREFUL OWNER.";
        if (result.Campaign) verdict = win ? "THE KING HAS FALLEN! THE NORTH IS OURS" : "THE STARTING FORTRESS HAS FALLEN";
        d.Label(verdict, 640, 115, 3);
        int spacing = 1170 / result.Crew.Count;
        for (int i = 0; i < result.Crew.Count; i++)
        {
            var w = result.Crew[i];
            int x = 55 + spacing * i + spacing / 2;
            d.Panel(x - 92, 160, 184, 226, Seats[w.Seat.Number]);
            d.Mark(w.Seat.Number, x, 186);
            Orc(w.Seat.Look, x, 298 + (win ? Wave(7, 6 + i) : 0), 10, 0, win ? 26 : 0);
            (string name, int amount)[] highlights = [("REPAIRED",w.Restored),("GATHERED",w.Gathered),
                ("DELIVERED",w.Delivered),("BUNDLES",w.Volleys),("BATCHES",w.Worked),("OIL",w.Oil)];
            var best = highlights.MaxBy(s => s.amount);
            string award = w.Passes >= 3 ? "TEAM PLAYER" : best.name switch
            {
                "REPAIRED" => "WALL DOCTOR", "GATHERED" => "HOARDER", "DELIVERED" => "EMPLOYEE OF THE MONTH",
                "BATCHES" => "SHOP BOSS", "OIL" => "FRY COOK", _ => "ON BREAK"
            };
            d.Label(best.amount == 0 && w.Passes == 0 ? "ON BREAK" : award, x, 207, 2, Gold, 164);
            d.Text(best.amount == 0 ? "ON DUTY" : best.name, x, 317, 3, Cream, true, 164);
            d.Text(best.amount == 0 ? "GRUNT" : best.amount.ToString(), x, 349, 3, Gold);
        }
        Menu(Session.Results, 410);
        if (win) Payday(636, 60);
        else Footer($"CREW  {Roster.All.Count(r => r.Wave <= game.Settings.Best)}/{Roster.All.Length}    /    BEST WAVE  {game.Settings.Best}");
    }
}
