using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    public MedalToasts Toasts { get; } = new();

    private void MedalBoard(bool? steamSynced)
    {
        var entries = Achievements.All;
        int earned = entries.Count(game.Unlocked);
        int active = entries.Count(entry => game.ActiveCheats.HasFlag(entry.Reward));
        d.Label("ACHIEVEMENTS", 640, 17, 6, Gold);
        string source = steamSynced switch { true => "STEAM", false => "SYNC PENDING", null => "LOCAL" };
        string progress = game.Preview ? "PREVIEW / NO SAVE" : $"{earned}/{entries.Count} MEDALS  /  {source}";
        d.Label(progress, 191, 17, 3, Cream, 308);
        d.Box(73, 48, 236, 8, Slate);
        d.Box(73, 48, 236 * earned / entries.Count, 8, Gold);
        d.Label(active == 1 ? "1 CHEAT ON" : $"{active} CHEATS ON", 1081, 14, 3, active > 0 ? Teal : Cream);
        d.Label(game.Ranked ? "HIGH SCORES ON" : "HIGH SCORES OFF", 1081, 44, 2, game.Ranked ? Lime : Gold);

        for (int i = 0; i < entries.Count; i++)
        {
            int x = 33 + i / Achievements.Rows * 612;
            int row = i % Achievements.Rows;
            if (row == 0)
            {
                d.Text("ACHIEVEMENT", x + 50, 78, 2, Gold, false);
                d.Text("CHEAT REWARD", x + 282, 78, 2, Gold, false);
                d.Text("STATE", x + 543, 78, 2, Gold);
            }
            MedalRow(entries[i], x, 99 + row * 41, game.Cursor == i);
        }

        var focus = entries[game.Cursor];
        bool unlocked = game.Unlocked(focus);
        bool enabled = game.ActiveCheats.HasFlag(focus.Reward);
        bool cosmetic = Achievements.Cosmetic.HasFlag(focus.Reward);
        d.Panel(33, 516, 1214, 119, Gold, Pine);
        MedalIcon(focus, 80, 569, unlocked);
        d.Text(focus.Name, 121, 532, 4, Gold, false, 465);
        d.Text(focus.Goal, 121, 571, 3, Cream, false, 465);
        d.Text(game.CanEarnRewards ? "CHECKED ON WAVE CLEAR" : "NEW UNLOCKS OFF",
            121, 604, 2, game.CanEarnRewards ? Muted : Gold, false);
        d.Box(613, 530, 2, 89, Brass);
        d.Text(focus.Modifier, 646, 532, 4, Teal, false, 560);
        d.Text(focus.Effect, 646, 571, 3, Cream, false, 560);
        string rule = cosmetic ? "COSMETIC  /  NO HIGH SCORES" : "GAMEPLAY  /  NO HIGH SCORES OR UNLOCKS";
        d.Text(rule, 646, 604, 2, Gold, false, 560);

        var keys = KeysFor(game.Team.Captain?.Device ?? game.MenuDevice);
        Prompt(Glyph.Vertical, "BROWSE", 132, 671);
        Prompt(Glyph.Horizontal, "COLUMN", 330, 671);
        if (unlocked) Prompt(keys.Confirm, enabled ? "TURN OFF" : "TURN ON", 550, 671);
        else d.Label("LOCKED", 606, 664, 2, Muted);
        Prompt(keys.Start, "CLEAR ALL", 785, 671);
        Prompt(keys.Back, "BACK", 1032, 671);
    }

    private void MedalRow(Achievement entry, int x, int y, bool selected)
    {
        bool unlocked = game.Unlocked(entry);
        bool active = game.ActiveCheats.HasFlag(entry.Reward);
        uint rim = selected ? Gold : active ? Teal : Brass;
        d.Panel(x, y, 602, 39, rim, selected ? Rust : Pine);
        if (unlocked) CheckMark(x + 26, y + 19);
        else
        {
            d.Oval(x + 26, y + 16, 8, 9, Muted);
            d.Oval(x + 26, y + 16, 5, 6, selected ? Rust : Pine);
            d.Box(x + 16, y + 16, 20, 13, Muted);
            d.Box(x + 24, y + 19, 4, 7, Black);
        }
        d.Text(entry.Name, x + 50, y + 10, 3, selected || unlocked ? Cream : Muted, false, 216);
        d.Text(entry.Modifier, x + 282, y + 12, 2, unlocked ? Teal : Muted, false, 208);
        if (active) d.Box(x + 508, y + 8, 70, 23, Teal);
        string state = !unlocked ? "LOCKED" : active ? "ON" : "OFF";
        d.Text(state, x + 543, y + 12, 2, active ? Black : Cream);
    }

    public void MedalIcon(Achievement entry, int x, int y, bool earned)
    {
        uint metal = earned ? Gold : Muted;
        for (int side = -1; side <= 1; side += 2)
            d.Rod(x + side * 6, y + 8, x + side * 14, y + 28, 12, earned ? Red : Slate);
        d.Oval(x, y, 24, 24, Black);
        d.Oval(x, y, 21, 21, metal);
        d.Oval(x, y, 17, 17, earned ? Rust : Slate);
        if (entry.Wave > 0)
        {
            d.Text(entry.Wave.ToString(), x, y - 10, 3, earned ? Cream : Muted, max: 26);
            return;
        }
        switch (entry.Reward)
        {
            case Cheat.LittleGrunts: d.Sprite(outfits, Costumes.Head(0), x, y, 29, 26); break;
            case Cheat.DiscoSiege:
                for (int i = -1; i <= 1; i++)
                    d.Sprite(outfits, Costumes.Head(i + 2), x + i * 9, y + (i == 0 ? 5 : -4), 15, 14);
                break;
            case Cheat.GiantGoods: Goods(Item.Log, x, y, 11); break;
            case Cheat.BottomlessPockets: d.Sprite(tools, Backpack, x, y, 28, 27); break;
            case Cheat.UnlimitedAmmo: Goods(Item.Arrows, x, y, 11); break;
            case Cheat.HotPotato: d.Sprite(tools, Fist, x, y, 23, 29); break;
            case Cheat.SuperGrunts: d.Sprite(tools, BattleAxe, x, y, 27, 29); break;
            case Cheat.GlassFortress: d.Sprite(workshop, Guard, x, y, 24, 28); break;
            case Cheat.MandatoryOvertime: d.Text("21", x, y - 10, 3, Cream); break;
            case Cheat.UnionRules: Goods(Item.Kit, x, y, 11); break;
            default: Crown(x, y + 2); break;
        }
    }

    private void DrawMedalToast()
    {
        if (Toasts.Current is not Achievement entry) return;
        // Keep timers, card choices and the middle of the settlement screen clear.
        bool inPlay = game.Page == Page.Yard && game.Tally == null;
        int x = inPlay ? 464 : 18;
        int y = game.Page == Page.Cards ? 2 : 12;
        float edge = Math.Min(Toasts.Age, MedalToasts.Duration - Toasts.Age);
        if (!game.Settings.ReducedMotion) y -= (int)(90 * (1 - Smooth(edge / .22f)));
        d.Panel(x, y, 352, 74, Gold, Pine);
        MedalIcon(entry, x + 40, y + 33, true);
        d.Text("ACHIEVEMENT UNLOCKED", x + 77, y + 9, 2, Gold, false, 260);
        d.Text(entry.Name, x + 77, y + 26, 3, Cream, false, 260);
        d.Text($"CHEAT: {entry.Modifier}", x + 77, y + 51, 2, Teal, false, 260);
    }
}
