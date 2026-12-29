using GruntWork.Core;

namespace GruntWork.Game;

internal sealed class MenuChant(Func<Slot, bool> available)
{
    private readonly Slot[] clips = Slot.MenuMoves.Where(available).ToArray();
    private int? previousCursor = 0;
    private int next;

    public Slot? Step(Page page, int cursor)
    {
        if (page != Page.Title)
        {
            previousCursor = null;
            next = 0;
            return null;
        }

        bool moved = previousCursor.HasValue && previousCursor != cursor;
        previousCursor = cursor;
        if (!moved || clips.Length == 0) return null;

        var clip = clips[next];
        next = (next + 1) % clips.Length;
        return clip;
    }
}
