using GruntWork.Core;

namespace GruntWork.Game;

internal enum VoiceMoment { Selection, LevelUp, Victory, Field }

internal readonly record struct VoiceCue(Recruit Character, VoiceMoment Moment)
{
    public static IEnumerable<VoiceCue> All => Roster.All.SelectMany(For);
    public static IEnumerable<VoiceCue> For(Recruit character) =>
        Enum.GetValues<VoiceMoment>().Select(moment => new VoiceCue(character, moment));

    public string Folder(string root) => Path.Combine(root, "Voices", Character.Name, Moment.ToString());
}

// Observe the host's completed tick without consuming the simulation's random sequence.
internal sealed class VoiceDirector(Func<VoiceCue, bool> available)
{
    private readonly HashSet<Seat> ready = [];
    private readonly List<Seat> picks = [];
    private int fieldDelay;
    private Recruit? lastSpeaker;

    public VoiceCue? Step(Session session, Page before, bool busy, bool call)
    {
        var members = session.Team.Members;
        if (session.Page == Page.Lobby)
        {
            if (ready.RemoveWhere(seat => !seat.Ready || !members.Contains(seat)) > 0)
                picks.RemoveAll(seat => !ready.Contains(seat));
            foreach (var seat in members)
                if (seat.Ready && ready.Add(seat)) picks.Add(seat);
            return busy ? null : NextPick();
        }
        if (before == Page.Lobby) ready.Clear();
        // A quick start can leave several simultaneous confirmations waiting to speak.
        if (picks.Count > 0 && session.Page == Page.Yard && session.World?.Clock < 0)
            return busy ? null : NextPick();
        picks.Clear();

        if (session.Page == Page.Cards && before is Page.Yard or Page.Vote)
            return Choose(members.Where(s => session.Hands.ContainsKey(s.Number)), VoiceMoment.LevelUp);
        if (session.Page == Page.Results && before == Page.Yard && session.World?.Health > 0)
            return Choose(members, VoiceMoment.Victory);

        if (session.Page != Page.Yard || session.World is not { Road: null, Cleared: false } world)
            return null;
        if (world.Clock <= 0)
        {
            fieldDelay = 0;
            return null;
        }
        if (fieldDelay == 0) fieldDelay = Random.Shared.Next(18, 29) * Siege.TickRate;
        if (call)
        {
            fieldDelay = Math.Max(fieldDelay, 5 * Siege.TickRate);
            return null;
        }
        if (busy && fieldDelay == 1) return null;
        if (--fieldDelay > 0) return null;
        return Choose(members, VoiceMoment.Field);
    }

    private VoiceCue? NextPick()
    {
        while (picks.Count > 0)
        {
            var cue = new VoiceCue(picks[0].Character, VoiceMoment.Selection);
            picks.RemoveAt(0);
            if (available(cue)) return cue;
        }
        return null;
    }

    private VoiceCue? Choose(IEnumerable<Seat> seats, VoiceMoment moment)
    {
        var options = seats.Select(s => new VoiceCue(s.Character, moment)).Distinct().Where(available).ToList();
        if (options.Count == 0) return null;
        if (options.Count > 1) options.RemoveAll(cue => cue.Character == lastSpeaker);
        var choice = options[Random.Shared.Next(options.Count)];
        lastSpeaker = choice.Character;
        return choice;
    }
}
