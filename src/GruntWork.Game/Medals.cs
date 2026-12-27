using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void MedalBoard()
    {
        var entries = Achievements.All;
        int rows = entries.Count / 2;
        d.Label("ACHIEVEMENTS", 640, 24, 6, Gold);
        d.Label(game.Preview ? "PREVIEW / SAVING OFF" : $"{entries.Count(game.Unlocked)} / {entries.Count} MEDALS",
            205, 41, 2, Cream);
        d.Label(game.Ranked ? "RECORDS ON" : "UNRANKED", 1075, 31, 2, game.Ranked ? Lime : Gold);
        d.Label("MEDALS ON WAVE CLEAR", 1075, 56, 2, Cream);
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            bool selected = i == game.Cursor;
            bool unlocked = game.Unlocked(entry);
            bool active = game.ActiveCheats.HasFlag(entry.Reward);
            int x = 45 + i / rows * 603, y = 91 + i % rows * 43;
            d.Panel(x, y, 587, 39, selected ? Gold : Brass, selected ? Rust : Pine);
            if (unlocked) CheckMark(x + 26, y + 19);
            else
            {
                d.Oval(x + 26, y + 19, 11, 11, Muted);
                d.Oval(x + 26, y + 19, 8, 8, Slate);
            }
            d.Text(entry.Modifier, x + 52, y + 10, 3, selected || unlocked ? Cream : Muted, false, 395);
            d.Text(!unlocked ? "LOCKED" : active ? "ON" : "OFF", x + 520, y + 12, 2, active ? Lime : Cream);
        }

        var focus = entries[game.Cursor];
        d.Panel(45, 530, 1190, 103, Gold, Pine);
        d.Text($"{focus.Name}   /   {focus.Goal}", 640, 546, 3, Gold, max: 1140);
        string rule = Achievements.Cosmetic.HasFlag(focus.Reward) ? "COSMETIC" : "NO RECORDS OR UNLOCKS";
        d.Text($"{focus.Effect}   /   {rule}", 640, 589, 2, Cream);
        var keys = KeysFor(game.Team.Captain?.Device ?? "WASD");
        ConfirmPrompt("TOGGLE", 350, 670);
        Prompt(keys.Start, "CLEAR ALL", 585, 670);
        Prompt(keys.Back, "BACK", 852, 670);
    }

    private string EarnedText()
    {
        var rewards = Achievements.All.Where(a => game.Earned.HasFlag(a.Reward)).Select(a => a.Modifier);
        return "NEW CHEATS: " + string.Join(" + ", rewards);
    }
}
