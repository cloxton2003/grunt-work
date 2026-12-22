using GruntWork.Core;
using System.Numerics;

namespace GruntWork.Game;

// Reproducible couch playthrough for frame inspection. Only sends ordinary inputs.
internal sealed class Playback(bool full = false, bool relaxed = false)
{
    private int frame;
    private Page last;
    private bool checkedPause;
    private readonly int[] routes = new int[6];
    private static readonly Vector2[][] Stops =
    [
        [new(114,596),new(445,395)],
        [new(1160,596),new(915,566)],
        [new(757,566),new(551,510),new(445,395),new(551,510)],
        [new(603,395),new(608,308),new(375,266),new(608,308)],
        [new(603,395),new(905,266)]
    ];

    public Reading[] Step(Session session)
    {
        if (last != session.Page) { last = session.Page; frame = 0; }
        frame++;
        return Enumerable.Range(0, 5).Select(i => Input(session, i)).ToArray();
    }
    private Reading Input(Session session, int i)
    {
        string id = "Demo" + i;
        if (session.Page == Page.Title) return new(id, id, full && i == 0 && frame == 2 ? Vector2.UnitY : default, i == 0 && frame == 4);
        if (session.Page == Page.Lobby)
        {
            bool captain = i == 0;
            var move = relaxed && captain ? frame switch
            {
                8 => Vector2.UnitY,
                10 => Vector2.UnitX,
                _ => default
            } : Vector2.Zero;
            // Preview different portraits, then restore the baseline crew for the siege.
            if (!relaxed && i > 0)
            {
                int steps = Math.Min(i, 3);
                if (frame % 2 == 0 && frame >= 6 && frame < 6 + steps * 2) move = Vector2.UnitX;
                if (frame % 2 == 0 && frame >= 14 && frame < 14 + steps * 2) move = -Vector2.UnitX;
            }
            return new(id, id, move, frame == 4 || captain && frame is 12 or 23,
                Start: frame == 21, Customize: captain && !relaxed && frame == 10,
                Setup: captain && relaxed && frame == 6);
        }
        if (session.Page == Page.Pause) return new(id, id, default, Start: i == 0 && frame == 12);
        if (!checkedPause && session.Page == Page.Yard && session.World?.Clock >= 400 && i == 0)
        {
            checkedPause = true;
            return new(id, id, default, Start: true);
        }
        if (session.Page is Page.Cards or Page.Vote)
        {
            var hand = session.Hands[i];
            int best = session.Page == Page.Vote ? (int)Fortress.Gears : i >= 3 ? (int)Perk.Heads : (int)Perk.Boots;
            int slot = Array.IndexOf(hand.Options, best);
            return new(id, id, frame == 8 && slot > 0 ? (slot == 1 ? Vector2.UnitX : -Vector2.UnitX) : default, frame == 24);
        }
        if (session.Page != Page.Yard || session.World == null || frame < 3) return new(id, id, default);
        var worker = session.World.Crew[i];
        var stops = Stops[i];
        int index = routes[i];
        var delta = stops[index] - worker.Position;
        if (delta.Length() < 9)
        {
            if (index == 0 ? worker.Count >= 2 || worker.Count > 0 && i >= 3 : worker.Count == 0 || stops[index].Y == 510 || stops[index].Y == 308)
                routes[i] = (index + 1) % stops.Length;
            return new(id, id, default);
        }
        return new(id, id, Vector2.Normalize(delta));
    }
}
