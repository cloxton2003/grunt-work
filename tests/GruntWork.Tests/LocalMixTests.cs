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
        Assert.Contains("Menu Heave", names);
        Assert.Contains("Menu Ho", names);
        Assert.All(Slot.MenuMoves, slot => Assert.False(slot.HasFallback));
        Assert.Contains("Call: Iron", names);
        Assert.DoesNotContain("Call: None", names);
    }

    [Fact]
    public void MenuChantAlternatesOnMovementOnlyAndRestartsOnReturn()
    {
        var chant = new MenuChant(_ => true);
        Assert.Null(chant.Step(Page.Title, 0));
        Assert.Equal("Menu Heave", chant.Step(Page.Title, 1)?.Name);
        Assert.Null(chant.Step(Page.Title, 1));
        Assert.Equal("Menu Ho", chant.Step(Page.Title, 0)?.Name);
        Assert.Equal("Menu Heave", chant.Step(Page.Title, Session.Title.Length - 1)?.Name);
        Assert.Null(chant.Step(Page.Settings, 0));
        Assert.Null(chant.Step(Page.Settings, 1));
        Assert.Null(chant.Step(Page.Title, 0));
        Assert.Equal("Menu Heave", chant.Step(Page.Title, 1)?.Name);
    }

    [Fact]
    public void MenuChantRepeatsASingleRecordingOrStaysSilent()
    {
        var chant = new MenuChant(slot => slot.Name == "Menu Ho");
        Assert.Equal("Menu Ho", chant.Step(Page.Title, 1)?.Name);
        Assert.Equal("Menu Ho", chant.Step(Page.Title, 2)?.Name);
        Assert.Null(new MenuChant(_ => false).Step(Page.Title, 1));
    }

    [Fact]
    public void EveryEditorSlotCanBeAssignedAndResolvedFromAnExportWithoutOriginalAssets()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var mix = new LocalMix(folder.FullName);
            var slots = Enum.GetValues<Bus>().SelectMany(Slot.All).ToList();
            Assert.Equal(slots.Count, slots.Select(slot => slot.Key).Distinct().Count());
            Assert.Equal(VoiceCue.All.Count(), Slot.All(Bus.Voices).Count());
            Assert.False(Slot.Call(Item.Iron).HasFallback);
            Assert.True(Slot.Effect(Sound.WaveStart).HasFallback);
            Assert.True(Slot.Reward.HasFallback);
            string input = Path.Combine(folder.FullName, "replacement.wav");
            File.WriteAllText(input, "replacement");
            foreach (var slot in slots)
            {
                Assert.Empty(mix.Resolve(slot).Files);
                mix[slot] = new(42, [input]);
                Assert.Equal(input, Assert.Single(mix.Resolve(slot).Files));
            }

            string output = folder.CreateSubdirectory("export").FullName;
            mix.Export(output);
            File.Delete(input);
            var game = new AudioSources(output);
            foreach (var slot in slots)
            {
                var source = game.Resolve(slot);
                Assert.Equal(42, source.Level);
                Assert.Equal("replacement", File.ReadAllText(Assert.Single(source.Files)));
            }
            Assert.True(File.Exists(Path.Combine(output, "Calls", "Iron.wav")));
            Assert.True(File.Exists(Path.Combine(output, "Calls", "WaveStart.wav")));
            Assert.True(File.Exists(Path.Combine(output, "Effects", "Reward.wav")));
            Assert.True(File.Exists(Path.Combine(output, "Ambience", "menu", "replacement.wav")));
            Assert.Throws<IOException>(() => mix.Export(output));
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void MutingAndRemovingDoNotExportUnwantedRecordings()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            string input = Path.Combine(folder.CreateSubdirectory("Music/menu").FullName, "track.mp3");
            File.WriteAllText(input, "local only");
            var menu = new Slot(Bus.Music, "Menu");
            var mix = new LocalMix(folder.FullName);
            mix[menu] = new(100, []);
            mix[Slot.Reward] = new(0, [Path.Combine(folder.FullName, "missing.wav")]);
            string output = folder.CreateSubdirectory("export").FullName;
            mix.Export(output);

            var game = new AudioSources(output);
            Assert.Empty(game.Resolve(menu).Files);
            Assert.Empty(game.Resolve(Slot.Reward).Files);
            Assert.Equal(0, game.Level(Slot.Reward));
            Assert.Equal(0, new LocalMix(output).Default(Slot.Reward).Level);
            Assert.True(File.Exists(input));
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void DuplicatePlaylistNamesDoNotLeaveAnIncompleteExport()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var mix = new LocalMix(folder.FullName);
            string first = Path.Combine(folder.CreateSubdirectory("a").FullName, "loop.wav");
            string second = Path.Combine(folder.CreateSubdirectory("b").FullName, "loop.wav");
            File.WriteAllText(first, "a");
            File.WriteAllText(second, "b");
            mix[new Slot(Bus.Music, "Gameplay")] = new(95, [first, second]);
            var output = folder.CreateSubdirectory("export");
            Assert.Throws<IOException>(() => mix.Export(output.FullName));
            Assert.Empty(output.GetFileSystemInfos());
        }
        finally { folder.Delete(true); }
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
