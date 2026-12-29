using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static uint TradeInk(Trade? trade) => trade switch
    {
        Trade.Runner => 0x73deff, Trade.Blacksmith => 0xff9d69, Trade.Lumberjack => Lime,
        Trade.Quartermaster => Gold, Trade.Defender => 0xff91a6, Trade.Foreman => 0xd7acff,
        _ => Teal
    };

    private static uint CardInk(Upgrade card) => card.Tier switch
    {
        Tier.Legendary => 0xe4a4ff, Tier.Evolution => 0x89e5ff, Tier.Mastery or Tier.Fortress => Gold,
        _ => TradeInk(card.Trade)
    };

    private void Paragraph(string text, int x, int y, int width, int size, int lines, bool sentenceCase = false)
    {
        void DrawLine(string value)
        {
            if (sentenceCase) d.Caption(value, x, y, size * 7, Cream, width);
            else d.Text(value, x, y, size, Cream, false, width);
        }

        string line = "";
        foreach (string word in text.Split(' '))
        {
            string next = line.Length > 0 ? line + " " + word : word;
            int length = sentenceCase ? d.CaptionWidth(next, size * 7) : d.TextWidth(next, size);
            if (lines > 1 && length > width)
            {
                DrawLine(line);
                line = word;
                y += size * 9 + 1;
                lines--;
            }
            else line = next;
        }
        DrawLine(line);
    }

    private void Emblem(Upgrade card, int x, int y, int radius)
    {
        uint color = CardInk(card);
        if (card.Special)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = MathF.PI * i / 4;
                int reach = radius + (i % 2 == 0 ? radius / 3 : radius / 5);
                d.Line(x, y, x + (int)(reach * Math.Cos(angle)), y + (int)(reach * Math.Sin(angle)), radius / 5, color);
            }
        }
        d.Oval(x, y, radius, radius, color);
        d.Oval(x, y, radius - 3, radius - 3, Pine);
        var item = card.Id switch
        {
            Perk.Heads or Perk.Stitch or Perk.Chain or Perk.Sharp or Perk.Supplies or Perk.Archers or Perk.Volley => Item.Arrows,
            Perk.Vein or Perk.Grip => Item.Ore,
            Perk.Smelt or Perk.Furnace or Perk.Echo or Perk.Bellows => Item.Iron,
            Perk.Timber or Perk.Lumber or Perk.Luck or Perk.Mother => Item.Log,
            Perk.Fire or Perk.Pyro or Perk.Reservoir or Perk.Oil => Item.Oil,
            Perk.Patch or Perk.Tools or Perk.Fortress or Perk.Parts or Perk.Reinforced => Item.Kit,
            _ => Item.None
        };
        if (item != Item.None) Goods(item, x, y, radius * 3 / 5);
        else
        {
            var source = card.Id switch
            {
                Perk.Pickaxe or Perk.Efficient => Pick,
                Perk.Axe or Perk.Resourceful => Axe,
                Perk.Phoenix or Perk.Warlord => Fire,
                Perk.Back or Perk.Bag or Perk.Warehouse or Perk.Heavy or Perk.Storage => Backpack,
                Perk.Boots or Perk.Sprint or Perk.Light or Perk.Fleet or Perk.Experienced => Boots,
                Perk.Thorns or Perk.Spikes or Perk.Gate or Perk.Plating => Mace,
                Perk.Chief or Perk.Motivator => BattleAxe,
                _ => Fist
            };
            d.Sprite(tools, source, x, y, radius * 1.43f, radius * 1.48f);
        }
        if (card.Id is Perk.Sprint or Perk.Smelt or Perk.Furnace or Perk.Chain)
            Flame(x + radius / 2, y - radius / 3, radius / 3);
    }

    private void TradePips(int x, int y, int owned, uint color, int step = 28)
    {
        for (int i = 0; i < Catalog.TradeSize; i++)
        {
            int left = x + i * step;
            d.Box(left, y, step - 4, 10, i < owned ? color : 0x61736b);
            if (i >= owned) d.Box(left + 2, y + 2, step - 8, 6, Pine);
        }
    }

    private static string Category(Upgrade card) => card is { Tier: Tier.Trade, Trade: Trade trade } ? trade.ToString() : card.Tier.ToString();

    private static string PathHint(Worker w, Upgrade card, Siege world)
    {
        if (card.Trade is Trade path)
        {
            if (card.Tier == Tier.Evolution) return $"EVOLVES {Catalog.Mastery(path).Name}";
            if (card.Tier == Tier.Mastery) return $"{path}  /  MASTERY {w.Masteries + 1} OF {Catalog.MasteryLimit}";
            if (w.Masteries == Catalog.MasteryLimit) return $"{path}  /  MASTERY LIMIT REACHED";
            return $"{w.TradeProgress(path)} > {w.TradeProgress(path) + 1} OF {Catalog.TradeSize}  /  {Catalog.Mastery(path).Name}";
        }
        if (card.Id == Perk.Blitz) return "LEGENDARY  /  BANK ONE WAVE";
        return card.Tier switch
        {
            Tier.Fortress => $"CREW VOTE  /  RANK {world.BaseRank(card.Id) + 1}",
            Tier.Veteran => $"RANK {w.Level(card.Id)} > {w.Level(card.Id) + 1}  /  MAX {card.Cap}",
            Tier.Supply => "ONE DELIVERY  /  NEXT WAVE",
            _ => "LEGENDARY  /  REST OF RUN"
        };
    }

    private void Choices(Siege world)
    {
        Payday(40, 1200 - game.ChoiceTicks);
        d.Panel(28, 79, 1224, 61, Brass, Pine);
        d.Text($"WAVE {world.Wave + 1}", 121, 98, 3, Gold);
        var next = world.PlanFor(world.Wave + 1);
        int slot = 0;
        foreach (char c in next.Pack.Distinct()) ThreatIcon(Catalog.Unit(c), 242 + slot++ * 71, 109);
        string advice = next.Boss is Foe boss ? "BOSS / " + boss : next.Pack.Contains('D') ? "EXPECT JAMS" :
            next.Pack.Contains('S') ? "BANK OIL" : next.Pack.Contains('H') ? "LOAD BOTH TOWERS" : "STOCK ARROWS";
        d.Text(game.Voting ? "MOST VOTES WIN / CAPTAIN BREAKS TIES" : advice, 811, 99, 3, Teal, max: 460);
        d.Text($"{(game.ChoiceTicks + 59) / 60} SEC", 1155, 98, 3);
        d.Box(39, 132, 1202 * game.ChoiceTicks / 1200, 3, Gold);

        int count = world.Crew.Count;
        int columns = count <= 3 ? count : (count + 1) / 2;
        for (int i = 0; i < count; i++)
        {
            int row = i / columns;
            int width = 1224 / Math.Min(columns, count - row * columns);
            int height = count <= 3 ? 487 : 241;
            int x = 28 + i % columns * width, y = 149 + row * 246;
            var w = world.Crew[i];
            var seat = w.Seat;
            game.Hands.TryGetValue(seat.Number, out var hand);
            uint color = Seats[seat.Number];
            d.Panel(x, y, width, height, color, Pine);
            d.Mark(seat.Number, x + 28, y + 25, 12);
            d.Text($"P{seat.Number + 1}  {w.Character.Name}", x + 51, y + 16, 2, color, false, 140);
            if (count == 1 && hand != null)
            {
                string hint = game.Voting ? "ONE UPGRADE FOR THE WHOLE CREW" :
                    w.NextLevel > world.LastWave ? "OVERTIME  /  RARE PICKS EVERY 5 LEVELS" :
                    $"4 SKILLS UNLOCK A MASTERY    /    {w.Masteries} OF 2 MASTERED";
                d.Text(hint, x + width / 2, y + 16, 2, Gold);
            }
            string status = game.Voting ? "VOTE" : $"LV {w.NextLevel}";
            if (!game.Voting && world.PickTarget - w.Picks > 1) status += $"  +{world.PickTarget - w.Picks - 1}";
            if (hand == null || hand.Locked) status = "READY";
            d.Text(status, x + width - 130, y + 16, 2, Cream, max: 104);
            Icon(InfoKey(seat.Device), x + width - 65, y + 24);
            Icon(KeysFor(seat.Device).Confirm, x + width - 28, y + 24);
            if (hand == null) { DrawRecruit(seat, x + width / 2, y + height - 20, 20); continue; }
            if (hand.Inspecting && !hand.Locked) InspectCard(world, w, hand, x, y, width, height);
            else if (count == 1) LargeCards(world, w, hand, x, y, width);
            else CompactCards(world, w, hand, x, y, width, height);
        }
        var device = game.Team.Captain?.Device;
        Prompt(Glyph.Horizontal, "BROWSE", 132, 674);
        Prompt(InfoKey(device), "MORE INFO", 367, 674);
        Prompt(KeysFor(device).Confirm, game.Voting ? "VOTE / JOIN" : "LOCK / JOIN", 649, 674);
        Prompt(KeysFor(device).Start, "PAUSE", 986, 674);
    }

    private void LargeCards(Siege world, Worker w, Hand hand, int x, int y, int width)
    {
        int step = (width - 28) / hand.Options.Length;
        for (int i = 0; i < hand.Options.Length; i++)
        {
            var card = Catalog.Perks[hand.Options[i]];
            uint color = CardInk(card);
            int left = x + 14 + i * step, mid = left + step / 2;
            bool active = hand.Cursor == i;
            d.Panel(left, y + 48, step - 4, 374, active ? Cream : color, active ? 0x285046u : 0x192f2b);
            d.Box(left + 10, y + 58, step - 24, 35, color);
            d.Text(Category(card), mid, y + 65, 3, Black);
            Emblem(card, mid, y + 174, 55);
            d.Label(card.Name, mid, y + 251, 4, Cream, step - 42);
            d.Text(card.Benefit, mid, y + 298, 3, color, max: step - 34);
            if (card.Tier == Tier.Trade && card.Trade is Trade path)
                TradePips(mid - 54, y + 349, w.TradeProgress(path), color);
            else if (card.Special) Crown(mid, y + 356);
            d.Text(PathHint(w, card, world), mid, y + 383, 2, Cream, max: step - 39);
            if (active) d.Box(left + 13, y + 411, step - 30, 5, Cream);
        }
        var selected = Catalog.Perks[hand.Selected];
        d.Text(selected.Detail, x + width / 2, y + 445, 3, Cream, max: width - 68);
    }

    private void CompactCards(Siege world, Worker w, Hand hand, int x, int y, int width, int height)
    {
        bool tall = height > 300;
        int step = tall ? 118 : 60;
        for (int i = 0; i < hand.Options.Length; i++)
        {
            var card = Catalog.Perks[hand.Options[i]];
            uint color = CardInk(card);
            bool active = hand.Cursor == i;
            int top = y + 47 + i * step;
            d.Panel(x + 10, top, width - 20, step, active ? Cream : Slate, active ? 0x33574du : 0x1a332d);
            if (active) d.Box(x + 17, top + 9, 5, step - 18, Seats[w.Seat.Number]);
            Emblem(card, x + (tall ? 65 : 53), top + step / 2, tall ? 33 : 21);
            int left = x + (tall ? 116 : 86);
            int available = width - (left - x) - 32;
            d.Text(card.Name, left, top + (tall ? 18 : 10), tall ? 3 : 2, Cream, false, available - (tall ? 0 : 113));
            d.Text(Category(card), tall ? left : x + width - 83, top + (tall ? 52 : 10), 2, color, !tall, tall ? available : 112);
            d.Text(card.Benefit, left, top + (tall ? 83 : 33), 2, Cream, false, available - 94);
            if (card.Trade is Trade path) TradePips(x + width - 109, top + (tall ? 85 : 35), w.TradeProgress(path), color, 20);
            else if (game.Voting && card.Tier == Tier.Fortress)
            {
                int votes = game.Hands.Values.Count(h => h.Selected == (int)card.Id && h.Locked);
                d.Text(votes == 1 ? "1 VOTE" : $"{votes} VOTES", x + width - 71, top + (tall ? 83 : 34), 2, Gold);
            }
        }
        if (tall && !hand.Locked) d.Text(PathHint(w, Catalog.Perks[hand.Selected], world), x + width / 2, y + 438, 2, Gold, max: width - 45);
    }

    private static string PreviewChange(Worker w, Upgrade card, Siege world)
    {
        string Increase(string label, int before) => $"{label}   {before} > {before + card.Step}";
        return card.Id switch
        {
            Perk.Smelt => w.SmeltSeconds == 0 ? $"FORGE ONLY > IRON IN {card.Step}S" : $"SMELT TIME   {w.SmeltSeconds}S > {card.Step}S",
            Perk.Furnace => $"SMELT TIME   {w.SmeltSeconds}S > INSTANT",
            Perk.Toss => $"THROW RANGE   {w.ThrowRange} > 460",
            Perk.Reach => Increase("DROP RANGE", Siege.DropRadius),
            Perk.Grip => Increase("METAL SLOTS", w.CapacityFor(Item.Iron)),
            Perk.Timber => Increase("LOG SLOTS", w.CapacityFor(Item.Log)),
            Perk.Bag or Perk.Back or Perk.Heavy or Perk.Warehouse => Increase("GENERAL SLOTS", w.CapacityFor(Item.None)),
            Perk.Patch or Perk.Tools => Increase("REPAIR HP", w.Repair),
            Perk.Thorns => $"SPIKES PER KIT   {w.SpikesPerKit} > {card.Step}",
            Perk.Gate => Increase("MAX GATE HP", world.MaxHealth),
            Perk.Storage => Increase("BIN SIZE", world.Capacity),
            Perk.Reservoir => Increase("OIL SLOTS", 3 + world.BaseBonus(Perk.Reservoir)),
            Perk.Heads => $"ONE BUNDLE   4 > {5 + (w.TradeProgress(Trade.Defender) + 1) / 2} SHOTS",
            _ when card.Trade is Trade path && card.Tier == Tier.Trade => $"MASTERY: {Catalog.Mastery(path).Detail}",
            _ => card.Benefit
        };
    }

    private void InspectCard(Siege world, Worker w, Hand hand, int x, int y, int width, int height)
    {
        var card = Catalog.Perks[hand.Selected];
        bool tall = height > 300;
        bool wide = width > 800;
        int mid = x + width / 2;
        uint color = CardInk(card);
        d.Panel(x + 11, y + 46, width - 22, height - 58, color, 0x1a3530);
        if (tall) Emblem(card, mid, y + 121, 43);
        d.Label($"<  {card.Name}  >", mid, y + (tall ? 187 : 58), tall ? 4 : 3, color, width - 68);
        int inset = wide ? 180 : 30;
        Paragraph(card.Detail, x + inset, y + (tall ? 242 : 93), width - inset * 2, tall ? 3 : 2, tall ? 5 : 4);
        if (wide)
        {
            string preview = PreviewChange(w, card, world);
            d.Box(x + 180, y + 349, width - 360, 2, Brass);
            if (d.TextWidth(preview, 3) > width - 120) Paragraph(preview, x + 180, y + 363, width - 360, 2, 3);
            else d.Text(preview, mid, y + 368, 3, color, max: width - 120);
        }
        d.Text(PathHint(w, card, world), mid, y + height - 58, 2, Gold, max: width - 60);
        d.Text($"{Category(card)}  /  CARD {hand.Cursor + 1} OF {hand.Options.Length}", mid, y + height - 36, 2, color);
    }
}
