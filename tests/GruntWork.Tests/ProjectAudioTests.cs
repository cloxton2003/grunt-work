using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public sealed class ProjectAudioTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory();
    private string Game => folder.CreateSubdirectory("game").FullName;
    private string MixPath => Path.Combine(folder.FullName, "manager", "mix.json");
    private LocalMix Open() => LocalMix.LoadManaged(MixPath, new ProjectAudio(Game, Path.Combine(folder.FullName, "originals")));
    public void Dispose() => folder.Delete(true);

    private string Clip(string name, string contents)
    {
        string path = Path.GetFullPath(name, folder.FullName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
        return path;
    }

    [Fact]
    public void SelectionsAndLevelsReachTheGameWithoutExportAndResetSurvivesRestart()
    {
        var menu = new Slot(Bus.Music, "Menu");
        var heave = Slot.MenuMoves[0];
        var mine = Slot.Effect(Sound.Mine);
        string first = Clip("one.wav", "first");
        string second = Clip("two.ogg", "second");
        string shout = Clip("download.wav", "heave");
        var mix = Open();
        mix.SaveAssignment(MixPath, menu, new(75, [first, second]));
        mix.SaveAssignment(MixPath, heave, new(80, [shout]));
        mix.SaveAssignment(MixPath, mine, new(43));
        File.Delete(first);
        File.Delete(shout);

        var game = new AudioSources(Game);
        Assert.Equal(2, game.Resolve(menu).Files.Count);
        Assert.Equal("first", File.ReadAllText(Path.Combine(Game, "Music", "menu", "one.wav")));
        Assert.Equal("heave", File.ReadAllText(Path.Combine(Game, "Effects", "Menu Heave.wav")));
        Assert.Equal(75, game.Level(menu));
        Assert.Equal(80, game.Level(heave));
        Assert.Equal(43, game.Level(mine));

        mix = Open();
        mix.SaveAssignment(MixPath, menu, new(75, [second]));
        Assert.Equal("second", File.ReadAllText(Assert.Single(menu.Defaults(Game))));
        mix.SaveAssignment(MixPath, heave, mix.Default(heave));
        Assert.Empty(heave.Defaults(Game));
        Assert.Equal(100, new AudioSources(Game).Level(heave));
        mix.SaveAssignment(MixPath, menu, new(0, []));
        Assert.Empty(menu.Defaults(Game));
        Assert.Equal(0, new AudioSources(Game).Level(menu));
        Assert.Equal(43, new AudioSources(Game).Level(mine));
    }

    [Fact]
    public void ReplacingAnEffectAndResettingRestoresTheOriginalFileAndLevel()
    {
        string target = Clip("game/Effects/Reward.wav", "default");
        Clip("game/AudioLevels.json", """{"Effects/Reward":64,"Music/Victory":47}""");
        var mix = Open();
        mix.SaveAssignment(MixPath, Slot.Reward, new(90, [Clip("new.wav", "replacement")]));
        Assert.Equal("replacement", File.ReadAllText(target));
        mix = Open();
        mix.SaveAssignment(MixPath, Slot.Reward, mix.Default(Slot.Reward));
        Assert.Equal("default", File.ReadAllText(target));
        Assert.Equal(64, new AudioSources(Game).Level(Slot.Reward));
        Assert.Equal(47, new AudioSources(Game).Level(new(Bus.Music, "Victory")));
    }

    [Fact]
    public void CallsCanSwitchBetweenSingleFileAndPlaylistWithoutResurrectingOldLines()
    {
        var slot = Slot.Call(Item.Ore);
        string legacy = Clip("game/Calls/Ore.wav", "original");
        string hidden = Clip("game/Calls/Ore/hidden.wav", "hidden");
        var mix = Open();
        mix.SaveAssignment(MixPath, slot, new(100, [legacy, Clip("01 - Ore!.wav", "captioned")]));
        Assert.False(File.Exists(legacy));
        Assert.False(File.Exists(hidden));
        Assert.Equal(2, slot.Defaults(Game).Count);
        Assert.Contains(slot.Defaults(Game), file => Slot.CallCaption(file) == "Ore!");
        mix.SaveAssignment(MixPath, slot, new(100, [mix.Resolve(slot).Files[0]]));
        Assert.Equal(legacy, Assert.Single(slot.Defaults(Game)));
        mix.SaveAssignment(MixPath, slot, new(100, []));
        Assert.Empty(slot.Defaults(Game));
        mix.SaveAssignment(MixPath, slot, mix.Default(slot));
        Assert.Equal("original", File.ReadAllText(legacy));
        Assert.Equal("hidden", File.ReadAllText(hidden));
    }

    [Fact]
    public void InvalidPlaylistAndFailedMixSaveLeaveTheProjectAndAssignmentIntact()
    {
        var slot = new Slot(Bus.Ambience, "Menu");
        string original = Clip("game/Ambience/menu/room.wav", "original");
        string one = Clip("a/room.wav", "one");
        string two = Clip("b/room.wav", "two");
        var mix = Open();
        Assert.Throws<IOException>(() => mix.SaveAssignment(MixPath, slot, new(77, [one, two])));
        Assert.Equal("original", File.ReadAllText(original));
        Directory.CreateDirectory(MixPath);
        var failure = Record.Exception(() => mix.SaveAssignment(MixPath, slot, new(77, [one])));
        Assert.True(failure is IOException or UnauthorizedAccessException, failure?.ToString());
        Assert.Equal("original", File.ReadAllText(original));
        Assert.False(File.Exists(Path.Combine(Game, AudioSources.LevelsFile)));
        Assert.Equal(new Assignment(), mix[slot]);
    }

    [Fact]
    public async Task CachedVoiceTakesAppendToTheProjectWithoutPublishingProfiles()
    {
        var mix = Open();
        var voices = new VoiceProject(MixPath, mix);
        var cue = VoiceCue.All.First();
        var slot = Slot.Voice(cue);
        Clip($"game/{slot.Key}/original.wav", "original");
        string file = Clip("manager/Generated-v2/recording.mp3", "generated");
        await voices.Record(new(cue, new("id", "name"), "model", "line", file, true), null, default);
        Assert.Equal(2, slot.Defaults(Game).Count);
        Assert.Contains(file, Open().Resolve(slot).Files);
        Assert.Equal("generated", File.ReadAllText(Path.Combine(cue.Folder(Game), "recording.mp3")));
        Assert.Empty(Directory.GetFiles(Game, "*.json", SearchOption.AllDirectories));
    }
}
