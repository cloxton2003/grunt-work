using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void Gallery(Seat seat)
    {
        uint color = Seats[seat.Number];
        d.Label($"P{seat.Number + 1}   /   HIRING HALL", 640, 23, 5, color);
        for (int index = 0; index < Roster.All.Length; index++)
        {
            var recruit = Roster.All[index];
            int x = 62 + index % Roster.Columns * 232;
            int y = 81 + index / Roster.Columns * 116;
            bool focus = game.Preview == index;
            bool locked = recruit.Wave > game.Settings.Best;
            d.Panel(x, y, 221, 106, focus ? color : locked ? Slate : Brass, focus ? Rust : Slate);
            if (locked && !focus) d.Opacity = .55f;
            Orc(recruit.Look, x + 47, y + 90, recruit.Talent == Talent.Cute ? 8 : 10,
                focus ? Wave(3, 7) : 0, focus ? 12 : 0);
            d.Opacity = 1;
            d.Text(recruit.Name, x + 151, y + 19, 3, focus ? color : Cream, max: 122);
            d.Text(locked ? $"WAVE {recruit.Wave}" : recruit.Talent.ToString().ToUpperInvariant(),
                x + 151, y + 53, 2, locked ? Gold : Teal, max: 122);
            if (index == seat.RecruitIndex) d.Mark(seat.Number, x + 195, y + 85, 9);
        }

        var preview = Roster.All[game.Preview];
        d.Panel(62, 549, 1149, 86, color);
        d.Text(preview.Name, 190, 577, 4, Gold);
        d.Text(preview.Benefit + "   /   " + preview.Quirk, 628, 580, 3, max: 625);
        bool available = preview.Wave <= game.Settings.Best;
        d.Text(available ? "AVAILABLE" : $"BEAT WAVE {preview.Wave}", 1078, 580, 3,
            available ? Teal : Gold, max: 213);
        Footer("MOVE   BROWSE      A / SPACE / ENTER / U   HIRE      B / Q / RSHIFT / O   CANCEL");
    }
}
