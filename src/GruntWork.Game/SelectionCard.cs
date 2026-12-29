using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private const uint LockFill = 0x303437, LockRim = 0x747979;

    private void SelectionCard(Seat seat, int x, int y, int width, int height)
    {
        bool solo = game.Team.Members.Count == 1;
        bool tall = height > 200;
        bool locked = !seat.Character.IsUnlocked(game.Settings.Best);
        int center = x + width / 2;
        int portraitWidth = solo ? 370 : tall && width > 500 ? 245 : 188;
        int left = x + portraitWidth;
        int span = x + width - left - (solo ? 70 : 18);
        d.Panel(x, y, width, height, Seats[seat.Number], locked ? LockFill : Pine);

        if (seat.Panel != LobbyPanel.Browse)
        {
            if (!locked)
            {
                var outfit = seat.Panel == LobbyPanel.Colours ? seat.Draft : seat.Look;
                Bust(RecruitArt.For(seat.Character.Talent, seat.Number), outfit, solo ? x + 167 : center - 105,
                    y + (solo ? height - 7 : tall ? 174 : 144), solo ? 46 : tall ? 25 : 21);
            }
            Editor(seat, center + (solo ? 50 : -25), y + (height - 151) / 2);
            return;
        }
        if (locked)
        {
            Padlock(x + portraitWidth / 2, y + height / 2 - 5, tall ? 3 : 2);
            d.Label(seat.Character.Name, left, y + (tall ? 91 : 39), solo ? 7 : 4, Muted, span, false);
            d.Text($"BEAT WAVE {seat.Character.Wave}", left, y + (tall ? 177 : 89), tall ? 4 : 3, Gold, false, span);
            return;
        }

        if (solo)
        {
            Bust(RecruitArt.For(seat.Character.Talent, seat.Number), seat.Look, x + 167, y + height - 7, 46);
        }
        else if (!seat.Inspecting && tall)
        {
            int feet = y + height - 30;
            int axis = x + portraitWidth / 2;
            Shadow(axis, feet, portraitWidth / 3, 10);
            DrawRecruit(seat, axis, feet, width > 500 ? 28 : 23);
        }
        else if (!seat.Inspecting)
        {
            Bust(RecruitArt.For(seat.Character.Talent, seat.Number), seat.Look, x + 98, y + height - 7, 22);
        }
        if (seat.Inspecting)
        {
            int inset = solo ? left : x + 23;
            InspectRecruit(seat, inset, y, x + width - inset - 23, tall, solo);
        }
        else if (seat.Ready)
        {
            ShadeCard(x, y, width, height, .48f);
            d.Label(seat.Character.Name, left, y + (tall ? 63 : 24), solo ? 8 : 4, Cream, span - 30, false);
            ReadyStamp(left, y + (tall ? 201 : 96), solo ? 10 : tall ? 6 : 5, span);
        }
        else
        {
            RecruitSummary(seat.Character, left, y, span, tall, solo);
        }
        if (solo) Prompt(InfoKey(seat.Device), seat.Inspecting ? "CLOSE" : "INFO", x + width - 123, y + 36);
        else Icon(InfoKey(seat.Device), x + width - 27, y + 24);
    }

    private void RecruitSummary(Recruit recruit, int left, int y, int span, bool tall, bool solo)
    {
        var guide = RecruitGuide.For(recruit);
        int nameSize = solo ? 7 : tall ? 5 : 4;
        d.Label(recruit.Name, left, y + (tall ? 29 : 12), nameSize, Cream, span - 32, false);
        JobBadge(guide.Role, left, y + (tall ? 106 : 56), span, solo ? 3 : 2);
        d.Box(left, y + (tall ? 143 : 75), span, 1, Brass);

        int height = solo ? 25 : tall && span > 300 ? 19 : 14;
        HintRow(guide.First, left, y + (tall ? 182 : 94), span, height, Cream);
        uint color = recruit.Pace < 1 || guide.Second.Icon == RecruitIcon.Warning ? Red :
            recruit.Pace > 1 ? Lime : Cream;
        HintRow(guide.Second, left, y + (tall ? 242 : 124), span, height, color);
    }

    private void JobBadge(RecruitHint role, int left, int y, int span, int size)
    {
        int radius = size * 6;
        int textWidth = Math.Min(d.TextWidth(role.Text, size), span - size * 29);
        int width = textWidth + size * 29;
        d.Box(left + radius, y - radius, width - 2 * radius, 2 * radius, Gold);
        d.Oval(left + radius, y, radius, radius, Gold);
        d.Oval(left + width - radius, y, radius, radius, Gold);
        HintIcon(role.Icon, left + size * 9, y, size * 11);
        d.Text(role.Text, left + size * 17, y - size * 7 / 2, size, Black, false, textWidth);
    }

    private void HintRow(RecruitHint hint, int left, int y, int span, int height, uint color)
    {
        int indent = height * 3;
        HintIcon(hint.Icon, left + height, y, height * 2);
        d.Caption(hint.Text, left + indent, y - height / 2, height, color, span - indent);
    }

    private void HintIcon(RecruitIcon icon, int x, int y, int size)
    {
        if (icon == RecruitIcon.Warning)
        {
            d.Label("!", x, y - size / 3, size / 10 + 1, Red);
            return;
        }
        if (icon == RecruitIcon.Throw)
        {
            int r = size / 2;
            int tip = x + r - 2;
            d.Line(x - r, y + r / 2, x, y - r / 4, size / 7, Gold);
            d.Line(x - 1, y - r / 4, tip, y - r / 4, size / 7, Gold);
            d.Line(tip, y - r / 4, tip - r / 2, y - 3 * r / 4, size / 7, Gold);
            d.Line(tip, y - r / 4, tip - r / 2, y + r / 4, size / 7, Gold);
            d.Oval(tip, y - r / 4, size / 14, size / 14, Gold);
            return;
        }
        if (icon == RecruitIcon.Drum)
        {
            WarDrum(x, y + 10, null);
            return;
        }
        var (sheet, source) = icon switch
        {
            RecruitIcon.Fist => (tools, Fist),
            RecruitIcon.Pack => (tools, Backpack),
            RecruitIcon.Boot => (tools, Boots),
            RecruitIcon.Pickaxe => (tools, Pick),
            RecruitIcon.Hatchet => (tools, Axe),
            RecruitIcon.Fire => (tools, Fire),
            RecruitIcon.Spikes => (tools, Mace),
            RecruitIcon.Shield => (caravan, Shield),
            RecruitIcon.Cart => (docks, Cart),
            RecruitIcon.Bin => (docks, Bin),
            RecruitIcon.Hammer => (workshop, Hammer),
            RecruitIcon.Arrows => (workshop, Icon(Item.Arrows)),
            RecruitIcon.Oil => (workshop, Icon(Item.Oil)),
            RecruitIcon.Log => (workshop, Icon(Item.Log)),
            RecruitIcon.Ore => (workshop, Icon(Item.Ore)),
            RecruitIcon.Iron => (workshop, Icon(Item.Iron)),
            _ => throw new ArgumentOutOfRangeException(nameof(icon))
        };
        float scale = (float)size / Math.Max(source.Width, source.Height);
        d.Sprite(sheet, source, x, y, source.Width * scale, source.Height * scale);
    }

    private void InspectRecruit(Seat seat, int left, int y, int span, bool tall, bool solo)
    {
        var recruit = seat.Character;
        string title = recruit.Specialty is Perk id ? $"{recruit.Name} / {Catalog.Get(id).Name}" : recruit.Name;
        if (seat.Ready) d.Label("READY", solo ? left : left + 70, y + 13, 2, Lime, center: false);
        d.Label(title, left, y + (tall ? 48 : 36), tall ? 4 : 3, Gold, span, false);
        Paragraph(recruit.Detail, left, y + (tall ? 103 : 62), span, solo ? 3 : 2, tall ? 6 : 3, sentenceCase: true);
        if (recruit.Pace != 1 && recruit.Talent != Talent.Speedy)
            HintRow(RecruitGuide.For(recruit).Second, left, y + (tall ? 253 : 129), span,
                tall ? 19 : 13, recruit.Pace < 1 ? Red : Lime);
    }

    private void ShadeCard(int x, int y, int width, int height, float opacity)
    {
        d.Opacity = opacity;
        d.Box(x + 6, y + 6, width - 12, height - 12, LockFill);
        d.Opacity = 1;
    }

    private void ReadyStamp(int left, int middle, int size, int maxWidth)
    {
        int half = Math.Min(d.TextWidth("READY", size) / 2 + 38, maxWidth / 2);
        d.Panel(left, middle - size * 6, half * 2, size * 12, Lime, Pine);
        CheckMark(left + 27, middle);
        d.Label("READY", left + half + 20, middle - size * 7 / 2, size, Lime, half * 2 - 76);
    }

    private void Padlock(int x, int y, int scale)
    {
        d.Oval(x, y, 9 * scale, 10 * scale, Gold);
        d.Oval(x, y, 5 * scale, 6 * scale, LockFill);
        d.Box(x - 11 * scale, y, 22 * scale, 16 * scale, Gold);
        d.Oval(x, y + 6 * scale, 3 * scale, 3 * scale, Black);
        d.Box(x - 2 * scale, y + 6 * scale, 4 * scale, 6 * scale, Black);
    }
}
