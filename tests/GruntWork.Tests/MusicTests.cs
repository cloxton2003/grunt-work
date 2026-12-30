using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class MusicTests
{
    [Fact]
    public void DuckingFollowsTheWholeLineAndReleasesAfterTheLastSpeaker()
    {
        var mix = new SpeechDucking();
        Assert.Equal(1f, mix.Update(.1f, false));
        Assert.InRange(mix.Update(.02f, true), .57f, .99f);
        Assert.Equal(.56f, mix.Update(3f, true), 3);
        mix.StartCall(2.3f);
        Assert.Equal(.56f, mix.Update(2.1f, false), 3);
        mix.StartCall(.05f);
        Assert.Equal(.56f, mix.Update(.1f, false), 3);
        Assert.Equal(.56f, mix.Update(.15f, false), 3);
        Assert.Equal(.78f, mix.Update(.2f, false), 3);
        Assert.Equal(1f, mix.Update(.2f, false));
    }

    [Fact]
    public void ShortCallsDoNotHoldTheBedDownForTwoSeconds()
    {
        var mix = new SpeechDucking();
        mix.StartCall(.5f);
        Assert.Equal(.56f, mix.Update(.5f, false), 3);
        Assert.Equal(1f, mix.Update(.4f, false));
    }

    [Fact]
    public void DiscoveryShufflesEachCycleAndSkipsUnavailableFiles()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            Assert.Null(new MusicLibrary(folder.FullName).Next());
            string[] names = ["first.MP3", "second.ogg", "third.Wav"];
            foreach (string name in names.Append("notes.txt"))
                File.WriteAllText(Path.Combine(folder.FullName, name), "");
            var library = new MusicLibrary(folder.FullName);
            string? last = null;
            for (int cycle = 0; cycle < 10; cycle++)
            {
                var tracks = names.Select(_ => Path.GetFileName(library.Next())).ToArray();
                Assert.NotEqual(last, tracks[0]);
                Assert.Equal(names, tracks.Order());
                last = tracks[^1];
            }
            foreach (string name in names) library.Reject(Path.Combine(folder.FullName, name));
            Assert.Null(library.Next());
        }
        finally { folder.Delete(true); }
        Assert.Null(new MusicLibrary(folder.FullName).Next());
    }

    [Fact]
    public void GameplayContinuesThroughIntermissionsAndOverlays()
    {
        var scene = MusicScene.Menu;
        foreach (var page in new[] { Page.Yard, Page.Cards, Page.Yard, Page.Pause, Page.Settings, Page.Recovery })
        {
            scene = MusicLibrary.Scene(page, true, scene);
            Assert.Equal(MusicScene.Gameplay, scene);
        }
        Assert.Equal(MusicScene.Victory, MusicLibrary.Scene(Page.Results, true, scene));
        Assert.Equal(MusicScene.Defeat, MusicLibrary.Scene(Page.Results, false, scene));
        Assert.Equal(MusicScene.Menu, MusicLibrary.Scene(Page.Lobby, true, scene));
    }
}
