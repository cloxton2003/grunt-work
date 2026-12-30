using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void CrewChoices(Siege world)
    {
        int count = world.Crew.Count;
        int columns = count <= 3 ? count : (count + 1) / 2;
        bool tall = count <= 3;
        int height = tall ? 416 : 205;
        for (int i = 0; i < count; i++)
        {
            int row = i / columns;
            int step = 1236 / Math.Min(columns, count - row * columns);
            int width = step - 8;
            int x = 26 + i % columns * step, y = 141 + row * 212;
            var worker = world.Crew[i];
            var seat = worker.Seat;
            game.Hands.TryGetValue(seat.Number, out var hand);
            uint color = Seats[seat.Number];
            TradeFrame(x, y, width, height, color, 0x281d1b);
            d.Mark(seat.Number, x + 23, y + 22, 10);
            Bust(RecruitArt.For(worker.Character.Talent, seat.Number), seat.Look, x + 57, y + 40, 6);
            d.Text($"P{seat.Number + 1}  {worker.Character.Name}", x + 81, y + 12, 3, color, false, width - 289);
            string status = game.Voting ? "VOTE" : $"LV {worker.NextLevel}";
            int extra = world.PickTarget - worker.Picks - 1;
            if (!game.Voting && extra > 0) status += $"  +{extra} MORE";
            if (hand == null || hand.Locked) status = "READY";
            d.Text(status, x + width - 145, y + 15, 2, Cream, max: 103);
            if (hand == null || hand.Locked) CheckMark(x + width - 34, y + 22);
            else
            {
                Icon(InfoKey(seat.Device), x + width - 66, y + 22);
                Icon(KeysFor(seat.Device).Confirm, x + width - 28, y + 22);
            }

            if (hand == null)
            {
                DrawRecruit(seat, x + width / 2, y + height - 35, tall ? 29 : 13);
                d.Text("WAITING FOR THE CREW", x + width / 2, y + height - 28, 2);
            }
            else if (hand.Inspecting && !hand.Locked)
                InspectCard(world, worker, hand, x + 8, y + 41, width - 16, height - 49);
            else
                CompactCards(world, worker, hand, x, y, width, tall);
        }
    }

    private void CompactCards(Siege world, Worker worker, Hand hand, int x, int y, int width, bool tall)
    {
        int step = tall ? 108 : 52;
        for (int i = 0; i < hand.Options.Length; i++)
        {
            var card = Catalog.Perks[hand.Options[i]];
            var style = CardStyle(card);
            uint color = CardInk(card);
            bool active = hand.Cursor == i;
            int top = y + 42 + i * step;
            int center = top + step / 2 - 1;
            int artWidth = tall ? 134 : 70;
            int left = x + artWidth + 31;
            int available = x + width - left - 26;
            uint rim = active ? hand.Locked ? Lime : Gold : 0x72523d;
            TradeFrame(x + 9, top, width - 18, step - 2, rim, style.Face, active && !hand.Locked);
            d.Sprite(style.Sheet, style.Scene, x + 19 + artWidth / 2, center, artWidth, artWidth / 2);
            if (active)
            {
                if (hand.Locked) CheckMark(x + 19 + artWidth / 2, center);
                else d.Label(">", x + 20, center - 11, 3, Gold);
            }
            int right = x + width - 78;
            d.Text(card.Name, left, top + (tall ? 14 : 8), tall ? 3 : 2, Cream, false, tall ? available : available - 107);
            d.Text(Category(card), tall ? left : right, top + (tall ? 45 : 8), 2, color, !tall, tall ? available : 104);
            d.Text(card.Benefit, left, top + (tall ? 73 : 28), 2, Cream, false, available - 85);
            if (card.Trade is Trade path)
                TradePips(x + width - 102, top + (tall ? 75 : 30), worker.TradeProgress(path), color, 19, card.Tier == Tier.Trade);
            else if (game.Voting)
            {
                int votes = game.Hands.Values.Count(h => h.Selected == (int)card.Id && h.Locked);
                d.Text(votes == 1 ? "1 VOTE" : $"{votes} VOTES", x + width - 63, top + (tall ? 73 : 28), 2, Gold, max: 75);
            }
        }
        if (tall)
            d.Text(PathHint(worker, Catalog.Perks[hand.Selected], world), x + width / 2, y + 382, 2, Gold, max: width - 38);
    }
}
