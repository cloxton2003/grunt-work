using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void SoloChoices(Siege world, Worker worker, Hand hand)
    {
        ProgressPanel(worker, world.Endless && worker.NextLevel > world.LastWave);
        if (hand.Inspecting)
        {
            SoloDetails(world, worker, hand);
            return;
        }

        // Leave short hands centred when the remaining pool has only one or two upgrades.
        const int step = 327;
        int start = 766 - step * hand.Options.Length / 2;
        for (int i = 0; i < hand.Options.Length; i++)
        {
            var card = Catalog.Perks[hand.Options[i]];
            OfferCard(world, worker, card, start + i * step + 7, hand.Cursor == i);
        }
    }

    private void ProgressPanel(Worker worker, bool overtime)
    {
        var seat = worker.Seat;
        var art = RecruitArt.For(worker.Character.Talent, seat.Number);
        TradeFrame(26, 172, 238, 382, 0xc58c4b, 0x2e201e);
        Bust(art, seat.Look, 145, 198, Toasts.Current == null ? 31 : 19);
        d.Sprite(tradeRibbons, NameScroll, 145, 200, 251, 59);
        d.Text(worker.Character.Name, 145, 185, 4, 0x351c10, max: 184);
        d.Text(RecruitGuide.For(worker.Character).Role.Text, 145, 236, 3, Gold, max: 205);
        d.Text(worker.SignatureUpgrade?.Benefit ?? worker.Character.Benefit, 145, 266, 2, Cream, max: 204);
        d.Box(47, 296, 196, 1, 0x987047);
        d.Text("YOUR TRADES", 145, 304, 3, 0xffdc92);
        string hint = overtime ? "RARE PICKS EVERY 5 LEVELS" : $"{Catalog.TradeSize} SKILLS UNLOCK A MASTERY";
        d.Text(hint, 145, 332, 2, Cream, max: 201);
        int y = 359;
        foreach (var trade in Catalog.Trades)
        {
            int progress = worker.TradeProgress(trade);
            uint color = TradeInk(trade);
            d.Text(trade.ToString(), 45, y, 2, Cream, false, 110);
            TradePips(165, y + 2, progress, color, 16);
            if (worker.Mastered(trade)) Crown(239, y + 9);
            y += 23;
        }
        d.Box(47, 498, 196, 1, 0x987047);
        d.Text($"MASTERIES   {worker.Masteries} / {Catalog.MasteryLimit}", 145, 514, 3, Gold, max: 199);
    }

    private void OfferCard(Siege world, Worker worker, Upgrade card, int x, bool active)
    {
        const int width = 313;
        int y = active ? 143 : 150;
        int mid = x + width / 2;
        var style = CardStyle(card);
        uint accent = CardInk(card);
        TradeFrame(x, y, width, 405, 0xb08053, style.Face, active);
        d.Sprite(style.Sheet, style.Scene, mid, y + 112, width - 18, 144);
        d.Box(x + 9, y + 183, width - 18, 2, active ? Gold : 0x9a764e);
        d.Sprite(tradeRibbons, style.Ribbon, mid, y + 27, width + 4, 55);
        d.SignText(Category(card), mid + 21, y + 24, 179, 21);
        d.Oval(x + 38, y + 27, 34, 34, 0x1a110d);
        Emblem(card, x + 38, y + 27, 31);

        d.Label(card.Name, mid, y + 196, 4, Cream, width - 34);
        d.Text(card.Benefit, mid, y + 234, 3, accent, max: width - 31);
        Paragraph(card.Detail, x + 21, y + 269, width - 42, 2, 4, sentenceCase: true);
        d.Box(x + 21, y + 346, width - 42, 1, 0x9c8050);
        if (card is { Tier: Tier.Trade, Trade: Trade trade })
        {
            int current = worker.TradeProgress(trade);
            TradePips(x + 25, y + 359, current, accent, 25, preview: true);
            d.Text($"AFTER PICK: {current + 1} / {Catalog.TradeSize}", mid + 52, y + 356, 2, Cream, max: 150);
            string mastery = worker.Masteries >= Catalog.MasteryLimit
                ? "MASTERY LIMIT REACHED" : $"MASTERY: {Catalog.Mastery(trade).Name}";
            d.Text(mastery, mid, y + 378, 2, Gold, max: width - 34);
        }
        else
        {
            d.Text(PathHint(worker, card, world), mid, y + 366, 2, Gold, max: width - 38);
        }
    }

    private void SoloDetails(Siege world, Worker worker, Hand hand)
    {
        var card = Catalog.Perks[hand.Selected];
        var style = CardStyle(card);
        uint accent = CardInk(card);
        TradeFrame(283, 146, 967, 407, accent, style.Face);
        d.Sprite(style.Sheet, style.Scene, 492, 261, 376, 186);
        d.Sprite(tradeRibbons, style.Ribbon, 492, 352, 413, 67);
        d.SignText(card.Name, 492, 349, 286, 27);

        // The other options stay visible while left/right cycles the expanded view.
        d.Text($"CARD {hand.Cursor + 1} OF {hand.Options.Length}", 492, 399, 2, Gold);
        for (int i = 0; i < hand.Options.Length; i++)
        {
            int center = 492 + (2 * i + 1 - hand.Options.Length) * 64;
            var option = Catalog.Perks[hand.Options[i]];
            var thumbnail = CardStyle(option);
            bool selected = hand.Cursor == i;
            TradeFrame(center - 59, 427, 118, 67, Brass, Black, selected);
            d.Sprite(thumbnail.Sheet, thumbnail.Scene, center, 460, 100, 49);
            d.Text(option.Name, center, 510, 2, selected ? Gold : Cream, max: 118);
        }

        const int left = 724, width = 492;
        d.Box(701, 171, 1, 356, Brass);
        d.Text(Category(card), left, 177, 3, accent, false, width);
        d.Label(PreviewChange(worker, card, world), left, 212, 4, Cream, width, false);
        Paragraph(card.Detail, left, 260, width, 3, 4, sentenceCase: true);
        d.Box(left, 381, width, 1, Brass);
        if (card is { Tier: Tier.Trade, Trade: Trade path } && worker.Masteries < Catalog.MasteryLimit)
        {
            var mastery = Catalog.Mastery(path);
            TradePips(left, 404, worker.TradeProgress(path), accent, preview: true);
            d.Text($"MASTERY AT {Catalog.TradeSize}: {mastery.Name}", left + 126, 398, 3, Gold, false, width - 126);
            Paragraph(mastery.Detail, left, 437, width, 2, 4, sentenceCase: true);
        }
        else
        {
            Emblem(card, left + 48, 460, 37);
            d.Text(PathHint(worker, card, world), left + 110, 437, 3, Gold, false, width - 110);
            d.Text(card.Benefit, left + 110, 476, 2, Cream, false, width - 110);
        }
    }
}
