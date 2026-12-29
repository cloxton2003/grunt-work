using GruntWork.Core;

namespace GruntWork.Game;

internal sealed class MusicPlayer : IDisposable
{
    private const float FadeSeconds = 1.5f;
    private readonly Dictionary<MusicScene, MusicLibrary> libraries = [];
    private readonly Dictionary<MusicScene, float> levels = [];

    public MusicPlayer(Func<Slot, AudioSource> resolve, Bus bus)
    {
        foreach (var scene in Enum.GetValues<MusicScene>())
        {
            var source = resolve(new Slot(bus, scene.ToString()));
            levels[scene] = source.Gain;
            libraries[scene] = new MusicLibrary(source.Files);
        }
    }

    private MusicScene scene, outgoingScene;
    private MusicTrack? current, outgoing;
    private float fadeSeconds = FadeSeconds;
    private float callSeconds;
    private float bandMix;

    public void DuckForCall() => callSeconds = 2.1f;

    public void Update(Session session, float seconds)
    {
        var next = MusicLibrary.Scene(session.Page, session.World?.Health > 0, scene);
        bool boosted = session.Page == Page.Yard && session.World is { Road: null } yard
            && (yard.RallyTicks > 0 || yard.BandOccupied);
        bandMix = Math.Clamp(bandMix + (boosted ? seconds : -seconds) * 2, 0, 1);
        float volume = session.Settings.Quiet ? 0 : session.Settings.MusicVolume / 10f * (.9f + .1f * bandMix);
        if (callSeconds > 0)
        {
            callSeconds = Math.Max(0, callSeconds - seconds);
            volume *= 1 - .44f * Math.Min(1, callSeconds / .4f);
        }
        if (scene != next)
        {
            FadeOut();
            scene = next;
        }

        if (outgoing != null && (!Advance(outgoing, seconds, volume * levels[outgoingScene], -seconds / fadeSeconds) || outgoing.Gain <= 0))
        {
            outgoing.Dispose();
            outgoing = null;
        }
        if (current != null && !Advance(current, seconds, volume * levels[scene], seconds / fadeSeconds))
        {
            current.Dispose();
            current = null;
        }

        if (current != null && (outgoing != null || current.Remaining > FadeSeconds || current.Gain < .5f))
            return;

        if (levels[scene] == 0) return;
        var library = libraries[scene];
        if (library.Next() is not string path) return;
        try
        {
            var track = new MusicTrack(path);
            FadeOut();
            current = track;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // User-supplied files can fail in either decoder or the native audio backend.
            library.Reject(path);
        }
    }

    private void FadeOut()
    {
        if (current == null) return;
        outgoing?.Dispose();
        outgoingScene = scene;
        outgoing = current;
        current = null;
        fadeSeconds = Math.Clamp(outgoing.Remaining, .05f, FadeSeconds);
    }

    private bool Advance(MusicTrack track, float seconds, float volume, float change)
    {
        try { return track.Update(seconds, volume, change); }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            if (track == current) libraries[scene].Reject(track.Path);
            return false;
        }
    }

    public void Dispose()
    {
        current?.Dispose();
        outgoing?.Dispose();
    }
}
