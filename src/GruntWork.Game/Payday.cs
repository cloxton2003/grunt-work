using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void Payday(int y, int age)
    {
        var names = Roster.Unlocks(game.RewardWave).Select(r => r.Name);
        string reward = string.Join(" + ", names);
        string title = game.Page == Page.Cards ? "LEVEL UP!" : "PAY DAY!";
        if (reward.Length > 0) title = "UNLOCKED   " + reward;
        if (game.Page == Page.Cards && game.World is Siege world)
        {
            if (game.Voting) title = "FORTRESS VOTE";
            else if (world.Endless && world.Crew.Any(w => w.NextLevel > world.LastWave && game.Hands.ContainsKey(w.Seat.Number)))
                title = "OVERTIME";
            else if (reward.Length == 0)
                title = game.Hands.Values.Any(hand => hand.Options.Any(i => Catalog.Perks[i].Tier == Tier.Mastery))
                    ? "MASTERY AVAILABLE" : "CHOOSE YOUR TRADE";
        }
        bool besideToast = game.Page == Page.Cards && Toasts.Current != null;
        d.Label(title, besideToast ? 694 : 640, y - 16, 5, Gold, besideToast ? 610 : 760);
        float open = game.Settings.ReducedMotion ? 1 : Math.Clamp(age / 18f, 0, 1);
        foreach (int x in new[] { 189, 1091 })
        {
            if (besideToast && x == 189) continue;
            for (int i = 0; i < 12; i++)
            {
                double angle = Math.Tau * i / 12;
                int u = x + (int)(Math.Cos(angle) * (40 + open * 40));
                int v = y + (int)(Math.Sin(angle) * (16 + open * 12));
                int radius = i % 3 == 0 ? 4 : 2;
                d.Line(u - radius, v, u + radius, v, 2, Gold);
                d.Line(u, v - radius, u, v + radius, 2, Cream);
            }
            d.Panel(x - 33, y, 66, 26, Gold, Rust);
            d.Panel(x - 34, y - 12 - (int)(open * 15), 68, 14, Gold, Rust);
            d.Box(x - 27, y - (int)(open * 13), 54, (int)(open * 13), Gold);
            d.Oval(x, y + 3, 9, 9, Cream);
            d.Box(x - 2, y, 4, 7, Black);
        }
    }
}
