using GruntWork.Core;

namespace GruntWork.Game;

internal enum MusicScene { Menu, Gameplay, Victory, Defeat }

internal sealed partial class MusicLibrary
{
    private readonly List<string> tracks;
    private int remaining;
    private string? last;
    internal bool HasTracks => tracks.Count > 0;
    internal MusicLibrary(IEnumerable<string> files) => tracks = files.ToList();

    public static MusicScene Scene(Page page, bool won, MusicScene current) => page switch
    {
        Page.Yard or Page.Cards or Page.Pause => MusicScene.Gameplay,
        Page.Results => won ? MusicScene.Victory : MusicScene.Defeat,
        Page.Settings or Page.Recovery => current,
        _ => MusicScene.Menu
    };

    public MusicLibrary(string directory) : this(Discover(directory)) { }

    internal static List<string> Discover(string directory)
    {
        try
        {
            if (!Directory.Exists(directory)) return [];
            return Directory.GetFiles(directory)
                .Where(path => Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".ogg" or ".wav").ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public string? Next()
    {
        if (tracks.Count == 0) return null;
        if (remaining == 0)
        {
            Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(tracks));
            remaining = tracks.Count;
            if (remaining > 1 && tracks[^1] == last)
                (tracks[0], tracks[^1]) = (tracks[^1], tracks[0]);
        }
        return last = tracks[--remaining];
    }

    public void Reject(string path)
    {
        int index = tracks.IndexOf(path);
        if (index < 0) return;
        if (index < remaining) remaining--;
        tracks.RemoveAt(index);
    }
}
