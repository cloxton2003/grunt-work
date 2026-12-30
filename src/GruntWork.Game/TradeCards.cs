using GruntWork.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
            Perk.Vein or Perk.Grip or Perk.Resourceful => Item.Ore,
            Perk.Smelt or Perk.Furnace or Perk.Echo or Perk.Bellows => Item.Iron,
            Perk.Timber or Perk.Lumber or Perk.Luck or Perk.Mother => Item.Log,
            Perk.Fire or Perk.Pyro or Perk.Reservoir or Perk.Oil => Item.Oil,
            Perk.Patch or Perk.Tools or Perk.Fortress or Perk.Parts or Perk.Reinforced => Item.Kit,
            _ => Item.None
        };
        if (item != Item.None) Goods(item, x, y, radius * 3 / 5);
        else if (card.Id is Perk.Chief or Perk.Motivator)
            HintIcon(RecruitIcon.Drum, x, y, radius);
        else
        {
            var source = card.Id switch
            {
                Perk.Pickaxe or Perk.Efficient => Pick,
                Perk.Axe => Axe,
                Perk.Phoenix or Perk.Warlord => Fire,
                Perk.Back or Perk.Bag or Perk.Warehouse or Perk.Heavy or Perk.Storage => Backpack,
                Perk.Boots or Perk.Sprint or Perk.Light or Perk.Fleet or Perk.Experienced => Boots,
                Perk.Thorns or Perk.Spikes or Perk.Gate or Perk.Plating => Mace,
                _ => Fist
            };
            d.Sprite(tools, source, x, y, radius * 1.43f, radius * 1.48f);
        }
        if (card.Id is Perk.Sprint or Perk.Smelt or Perk.Furnace or Perk.Chain)
            Flame(x + radius / 2, y - radius / 3, radius / 3);
    }

    private void TradePips(int x, int y, int owned, uint color, int step = 28, bool preview = false)
    {
        for (int i = 0; i < Catalog.TradeSize; i++)
        {
            int left = x + i * step;
            bool next = preview && i == owned;
            d.Box(left, y, step - 4, 10, next ? Gold : i < owned ? color : 0x7f735f);
            if (i >= owned) d.Box(left + 2, y + 2, step - 8, 6, next ? 0xb46617u : 0x1c1715u);
            if (next)
            {
                int center = left + (step - 4) / 2;
                d.Box(center - 3, y + 4, 6, 2, Cream);
                d.Box(center - 1, y + 2, 2, 6, Cream);
            }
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
            return $"{w.TradeProgress(path) + 1} / {Catalog.TradeSize} TOWARD {Catalog.Mastery(path).Name}";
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

    // Atlas order, left to right. Both sheets have two columns and four rows.
    private enum Illustration
    {
        Forge, Wood, Mine, Boots, Pack, Shield, Drum, Treasure,
        Bow, Gate, Oil, Repairs, Arrows, Parcel, Spikes, Iron
    }

    private static Illustration Artwork(Upgrade card) => card.Id switch
    {
        Perk.Resourceful or Perk.Vein or Perk.Efficient => Illustration.Mine,
        Perk.Fleet or Perk.Experienced => Illustration.Boots,
        Perk.Heavy or Perk.Storage => Illustration.Pack,
        Perk.Craftsman or Perk.Busy or Perk.Echo => Illustration.Forge,
        Perk.Bows or Perk.Archers or Perk.Sharp or Perk.Heads => Illustration.Bow,
        Perk.Gate or Perk.Reinforced or Perk.Fortress => Illustration.Gate,
        Perk.Reservoir or Perk.Fire or Perk.Pyro or Perk.Oil => Illustration.Oil,
        Perk.Tools or Perk.Parts or Perk.Patch => Illustration.Repairs,
        Perk.Volley or Perk.Supplies or Perk.Chain or Perk.Stitch => Illustration.Arrows,
        Perk.Toss or Perk.Cannon or Perk.Reach or Perk.Relay => Illustration.Parcel,
        Perk.Thorns or Perk.Spikes => Illustration.Spikes,
        Perk.Grip or Perk.Smelt or Perk.Furnace => Illustration.Iron,
        Perk.Plating => Illustration.Shield,
        _ => card.Trade switch
        {
            Trade.Blacksmith => Illustration.Forge, Trade.Lumberjack => Illustration.Wood,
            Trade.Runner => Illustration.Boots, Trade.Quartermaster => Illustration.Pack,
            Trade.Defender => Illustration.Shield, Trade.Foreman => Illustration.Drum,
            _ => Illustration.Treasure
        }
    };

    private (Texture2D Sheet, Rectangle Scene, Rectangle Ribbon, uint Face) CardStyle(Upgrade card)
    {
        var art = Artwork(card);
        var sheet = art < Illustration.Bow ? tradeScenes : tradeDefense;
        int tile = (int)art % 8;
        (int top, uint face) = card.Trade switch
        {
            Trade.Blacksmith => (478, 0x33201du),
            Trade.Lumberjack => (655, 0x192c24u),
            Trade.Runner => (833, 0x152937u),
            Trade.Foreman => (1010, 0x2b2037u),
            Trade.Defender => (1186, 0x341e27u),
            _ => (1364, 0x302419u)
        };
        // Inset the source slightly so adjacent scenes never bleed through.
        var scene = new Rectangle(5 + tile % 2 * 627, 5 + tile / 2 * 313, 617, 304);
        return (sheet, scene, new Rectangle(3, top, 1018, 168), face);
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
            _ => card.Benefit
        };
    }

    private void InspectCard(Siege world, Worker worker, Hand hand, int x, int y, int width, int height)
    {
        var card = Catalog.Perks[hand.Selected];
        var style = CardStyle(card);
        bool tall = height > 300;
        int mid = x + width / 2;
        uint color = CardInk(card);
        TradeFrame(x, y, width, height, color, style.Face);
        if (tall)
        {
            d.Sprite(style.Sheet, style.Scene, mid, y + 71, 212, 106);
            d.Sprite(tradeRibbons, style.Ribbon, mid, y + 127, 304, 50);
            d.SignText(card.Name, mid, y + 125, 207, 21);
        }
        else
            d.Label(card.Name, mid, y + 10, 3, color, width - 48);
        const int inset = 19;
        Paragraph(card.Detail, x + inset, y + (tall ? 169 : 41), width - 2 * inset, 2, tall ? 4 : 3, sentenceCase: true);
        if (tall)
        {
            d.Box(x + inset, y + 246, width - 2 * inset, 1, Brass);
            string preview = PreviewChange(worker, card, world);
            if (card is { Tier: Tier.Trade, Trade: Trade path } && worker.Masteries < Catalog.MasteryLimit)
            {
                var mastery = Catalog.Mastery(path);
                preview = $"Mastery at {Catalog.TradeSize}: {mastery.Benefit}";
            }
            d.Text(preview, mid, y + 271, 2, Cream, max: width - 2 * inset);
        }
        d.Text(PathHint(worker, card, world), mid, y + height - 53, 2, Gold, max: width - 34);
        d.Text($"{Category(card)}  /  CARD {hand.Cursor + 1} OF {hand.Options.Length}", mid, y + height - 30, 2, color, max: width - 34);
    }
}
