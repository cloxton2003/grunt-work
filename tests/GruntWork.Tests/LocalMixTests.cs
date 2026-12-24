using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class LocalMixTests
{
    [Fact]
    public void SilentSceneAndOverrideRoundTripWithoutChangingSourceFiles()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            string path = Path.Combine(folder.FullName, "mix.json");
            string music = Directory.CreateDirectory(Path.Combine(folder.FullName, "Music", "menu")).FullName;
            string track = Path.Combine(music, "song.MP3");
            File.WriteAllText(track, "untouched");
            var menu = new Slot(Bus.Music, "Menu");
            var ambience = new Slot(Bus.Ambience, "Menu");
            var mix = LocalMix.Load(path);
            Assert.Equal([track], menu.Defaults(folder.FullName));
            mix[menu] = new(100, []);
            mix[ambience] = new(35, [track]);
            mix.Save(path);

            var loaded = LocalMix.Load(path);
            Assert.Empty(loaded[menu].Files!);
            Assert.Equal(35, loaded[ambience].Level);
            Assert.Equal([track], loaded[ambience].Files);
            loaded[menu] = new();
            loaded.Save(path);
            Assert.Null(LocalMix.Load(path)[menu].Files);
            Assert.Equal("untouched", File.ReadAllText(track));
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void EffectSlotsCoverGeneratedEffectsRewardAndCalls()
    {
        var names = Slot.All(Bus.Effects).Select(slot => slot.Name).ToArray();
        Assert.All(Enum.GetNames<Sound>(), cue => Assert.Contains(cue, names));
        Assert.Contains("Reward", names);
        Assert.Contains("Call: Iron", names);
        Assert.DoesNotContain("Call: None", names);
    }

    [Theory]
    [InlineData("""{"Music/Menu":{"Level":101}}""")]
    [InlineData("""{"Effects/Chop":{"Files":[]}}""")]
    [InlineData("""{"Ambience/Menu":{"Files":["relative.wav"]}}""")]
    public void InvalidAssignmentsAreRejected(string json)
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, json);
            Assert.Throws<InvalidDataException>(() => LocalMix.Load(path));
        }
        finally { File.Delete(path); }
    }
}
