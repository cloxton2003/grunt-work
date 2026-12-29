using System.Numerics;
using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

// Stagger stacks, not individual units: even a full six-player yard resolves in two seconds.
internal static class CollectionTiming
{
    public const int Flight = 30;
    public static int Arrival(WaveTally tally, int index) =>
        40 + index * 26 / Math.Max(1, tally.Pickups.Count - 1);
}

internal sealed partial class Picture
{
    private const int HudBarWidth = 130;
    private const int TallyBarWidth = 350;
    private const int HudBarY = 41;
    private const int BarCenter = 628; // Center the frame, including the wider XP readout.

    private void ExperienceBar(int y, int level, float xp, int goal, bool full, int width)
    {
        int left = BarCenter - width / 2;
        int fill = full ? width : (int)(width * xp / goal);
        d.Panel(left - 86, y - 21, width + 196, 42, Brass, Pine);
        d.Text($"LV {level}", left - 43, y - 7, 2, Gold);
        d.Text(full ? "MAX" : $"{(int)xp}/{goal} XP", left + width + 52, y - 7, 2, Cream, max: 91);
        d.Box(left - 2, y - 10, width + 4, 20, Black);
        d.Box(left, y - 8, width, 16, 0x4a4941);
        d.Box(left, y - 8, fill, 16, 0x239978);
        d.Box(left, y - 8, fill, 12, Teal);
        d.Box(left, y - 7, fill, 3, 0xccffe2);
        if (fill > 1) d.Box(left + fill - 2, y - 8, 2, 16, Cream);
    }

    private void CollectStock(Siege world, WaveTally tally)
    {
        bool still = game.Settings.ReducedMotion;
        int age = tally.Age;
        float open = still ? 1 : Smooth(age / 12f);
        d.Opacity = open * .62f;
        d.Box(0, 0, 1280, 720, Black);
        d.Opacity = 1;

        int y = HudBarY + (int)(open * 107);
        float gained = 0;
        for (int i = 0; i < tally.Pickups.Count; i++)
        {
            var stack = tally.Pickups[i];
            int landed = age - CollectionTiming.Arrival(tally, i);
            gained += stack.Experience * (still ? 1 : Smooth(landed / 10f));
        }
        var (level, remaining) = world.Settle(tally.StartingLevel, tally.StartingXp + (int)gained);
        int levels = level - tally.StartingLevel;
        int goal = world.CostAt(level);
        bool full = level == world.PickLimit;
        d.Opacity = open;
        d.Label($"WAVE {world.Wave} CLEAR", 640, y - 109, 5, Gold);
        string haul = tally.TotalXp == 0 ? "NO OVERSTOCK" : $"OVERSTOCK   +{tally.TotalXp} XP";
        d.Label(haul, 640, y - 58, 3, Cream);
        d.Opacity = 1;
        ExperienceBar(y, level + 1, remaining, goal, full, HudBarWidth + (int)((TallyBarWidth - HudBarWidth) * open));

        if (!still)
        {
            int bank = tally.StartingXp;
            for (int i = 0; i < tally.Pickups.Count; i++)
            {
                var (picks, xp) = world.Settle(tally.StartingLevel, bank);
                int tip = TallyBarWidth * xp / world.CostAt(picks);
                var target = new Vector2(BarCenter - TallyBarWidth / 2 + tip, y);
                CollectStack(tally.Pickups[i], target, age - CollectionTiming.Arrival(tally, i), i);
                bank += tally.Pickups[i].Experience;
            }
        }

        if (world.FinalWave) return;
        if (world.NeedsCards)
        {
            if (levels == 0) return;
            string title = levels == 1 ? "LEVEL UP!" : $"{levels} LEVELS UP!";
            int rise = still ? 0 : (int)(10 * (1 - Smooth((age - 66) / 10f)));
            d.Label(title, 640, y + 42 + rise, 5, Lime);
            int spread = d.TextWidth(title, 5) / 2 + 30;
            for (int side = -1; side <= 1; side += 2)
            {
                int x = 640 + side * (spread - rise);
                for (int ray = -1; ray <= 1; ray++)
                {
                    int length = ray == 0 ? 24 : 15;
                    d.Rod(x, y + 59 + ray * 10, x + side * length, y + 59 + ray * 20, 4, Gold);
                }
            }
        }
        else
        {
            if (still || age >= 76) d.Label("KEEP 1 PER SLOT  /  EXTRAS EARN XP", 640, y + 40, 3, Cream);
            if (game.RewardWave > 0) Payday(653, age);
        }
    }

    private void CollectStack(StockPickup stack, Vector2 target, int landed, int index)
    {
        if (landed < -CollectionTiming.Flight || landed >= 12) return;
        if (landed >= 0)
        {
            float burst = landed / 12f;
            d.Opacity = 1 - burst;
            for (int i = 0; i < 8; i++)
            {
                float angle = MathF.Tau * i / 8;
                var ray = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                var start = target + ray * (5 + 21 * burst);
                var end = start + ray * (9 - 7 * burst);
                d.Line((int)start.X, (int)start.Y, (int)end.X, (int)end.Y, 3, Gold);
            }
            d.Opacity = 1;
            return;
        }

        var origin = stack.Origin - new Vector2(0, 15);
        float bend = index % 2 == 0 ? -76 : 76;
        Vector2 Path(float t)
        {
            float travel = t * t;
            return Vector2.Lerp(origin, target, travel) +
                new Vector2(bend, -110) * (4 * t * (1 - t));
        }

        float t = 1 + (float)landed / CollectionTiming.Flight;
        var at = Path(t);
        for (int i = 6; i > 0; i--)
        {
            var spark = Path(Math.Max(0, t - i * .034f));
            d.Opacity = (7 - i) * .12f;
            d.Oval((int)spark.X, (int)spark.Y, 8 - i, 8 - i, Gold);
        }
        int size = (int)((15 + 6 * MathF.Sin(MathF.PI * t)) * (1 - Smooth((t - .8f) * 5)));
        int x = (int)at.X, y = (int)at.Y;
        d.Opacity = .28f;
        d.Oval(x, y, size + 9, size + 9, Gold);
        d.Opacity = 1;
        Goods(stack.Item, x, y, size);
        if (stack.Count > 1 && t < .72f)
        {
            d.Oval(x + 21, y + 14, 16, 13, Black);
            d.Text(stack.Count.ToString(), x + 21, y + 7, 2, Cream, max: 26);
        }
    }
}
