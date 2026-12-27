using GruntWork.Core;

namespace GruntWork.Game;

internal sealed partial class VoicePlayer : IDisposable
{
    private readonly Dictionary<VoiceCue, MusicLibrary> libraries = VoiceCue.All.ToDictionary(
        cue => cue, cue => new MusicLibrary(cue.Folder(AppContext.BaseDirectory)));
    private readonly Dictionary<VoiceCue, float> levels = [];
    private readonly VoiceDirector director;
    private MusicTrack? current;
    private VoiceCue playing;

    public VoicePlayer()
    {
        director = new(cue => libraries[cue].HasTracks && levels.GetValueOrDefault(cue, 1f) > 0);
    }

    public bool Step(Session session, Page before, bool call)
    {
        float volume = session.Settings.Quiet ? 0 : session.Settings.Volume * .094f;
        float seconds = 1f / (before == Page.Yard ? Siege.TickRate : 60);
        if (current != null)
        {
            if (call || volume == 0 || session.Page is Page.Pause or Page.Recovery or Page.Tavern or Page.Title
                || playing.Moment == VoiceMoment.Selection && session.Page == Page.Yard && session.World?.Clock >= 0
                || playing.Moment == VoiceMoment.Field && session.Page != Page.Yard
                || playing.Moment == VoiceMoment.Victory && session.Page != Page.Results)
                Stop();
            else Advance(seconds, volume);
        }

        var next = director.Step(session, before, current != null, call);
        if (next is not VoiceCue cue || volume == 0 || call) return false;
        Stop();
        playing = cue;
        if (libraries[cue].Next() is not string path) return false;
        try
        {
            current = new MusicTrack(path);
            Advance(0, volume);
            return current != null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            libraries[cue].Reject(path);
            return false;
        }
    }

    private void Advance(float seconds, float volume)
    {
        if (current == null) return;
        try
        {
            if (!current.Update(seconds, volume * levels.GetValueOrDefault(playing, 1f), 1)) Stop();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            libraries[playing].Reject(current.Path);
            Stop();
        }
    }

    private void Stop()
    {
        current?.Dispose();
        current = null;
    }

    public void Dispose() => Stop();
}
