using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void BuildSheet(Siege world, Seat owner)
    {
        var w = world.Crew.Single(worker => worker.Seat == owner);
        var cards = game.BuildCards(owner);
        var card = cards[game.BuildIndex];
        uint color = CardInk(card);
        d.Label($"P{owner.Number + 1}   /   {w.Character.Name}   /   LEVEL {w.Picks + 1}", 640, 35, 5, Gold);
        d.Text(w.AbilityDetail, 640, 81, 2, Cream, max: 1110);
        d.Panel(47, 110, 563, 500, Seats[owner.Number], Pine);
        d.Label($"TRADES    /    {w.Masteries} MASTERED", 328, 137, 3, Cream);
        int y = 200;
        foreach (var trade in Catalog.Trades)
        {
            uint ink = TradeInk(trade);
            d.Text(trade.ToString(), 83, y, 3, ink, false, 205);
            int count = w.TradeProgress(trade);
            TradePips(317, y + 5, count, ink);
            if (w.Mastered(trade)) Crown(519, y + 13);
            else d.Text(count == Catalog.TradeSize && w.Masteries < Catalog.MasteryLimit ? "READY" : $"{count}/4", 519, y + 3, 2);
            y += 45;
        }
        d.Box(83, 481, 490, 2, Brass);
        d.Text($"SLOTS {w.CapacityFor(Item.None)}    LOGS {w.CapacityFor(Item.Log)}    METAL {w.CapacityFor(Item.Ore)}", 328, 505, 2, Teal);
        d.Text($"PACE {w.Pace:P0}    THROW {w.ThrowRange}    KIT +{w.Repair}", 328, 545, 2, Cream, max: 480);
        d.Panel(632, 110, 601, 500, color, 0x19342e);
        bool owned = w.Has(card.Id) || world.BaseRank(card.Id) > 0;
        int rank = w.Level(card.Id) + world.BaseRank(card.Id);
        string state = !owned ? "NOT LEARNED" : card.Tier == Tier.Supply || card.Id == Perk.Blitz ? $"PICKED X{rank}" :
            card.Cap > 1 ? $"RANK {rank}" : "LEARNED";
        d.Label($"{Category(card)}   /   {state}", 932, 139, 3, color);
        Emblem(card, 932, 251, 57);
        d.Label(card.Name, 932, 346, 5, Cream, 528);
        Paragraph(card.Detail, 684, 418, 500, 3, 4);
        d.Text(card.Trade is Trade path ? $"{path}  /  {Catalog.Mastery(path).Name}" : card.Benefit, 932, 552, 2, Gold);
        Prompt(Glyph.Horizontal, $"INSPECT   {game.BuildIndex + 1}/{cards.Length}", 357);
        Prompt(InfoKey(owner.Device), "BACK TO PAUSE", 712);
    }
}
