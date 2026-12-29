using GruntWork.Game;

namespace GruntWork.Tests;

public sealed class AudioLibraryTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory();
    public void Dispose() => folder.Delete(true);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mp3BecomesAnIndependentMonoPcmEffect(bool stereo)
    {
        string input = Path.Combine(folder.FullName, "Heave.MP3");
        byte[] original = TestAudio.Mp3(stereo);
        File.WriteAllBytes(input, original);
        var library = new AudioLibrary(folder.FullName);
        string wave = library.Import(Bus.Effects, input);
        Assert.Equal("Heave.wav", Path.GetFileName(wave));
        Assert.Equal(wave, library.Import(Bus.Effects, input));
        Assert.Equal(original, File.ReadAllBytes(input));
        File.Delete(input);

        string path = Path.Combine(folder.FullName, "mix.json");
        var slot = Slot.MenuMoves[0];
        new LocalMix(folder.FullName).SaveAssignment(path, slot, new(65, [wave]));
        var mix = LocalMix.Load(path);
        Assert.Equal(wave, Assert.Single(mix.Resolve(slot).Files));
        string export = folder.CreateSubdirectory("export").FullName;
        mix.Export(export);
        var source = new AudioSources(export).Resolve(slot);
        Assert.Equal(65, source.Level);
        var bytes = File.ReadAllBytes(Assert.Single(source.Files));
        Assert.True(bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8));
        Assert.Equal(bytes.Length - 8, BitConverter.ToInt32(bytes, 4));
        Assert.True(bytes.AsSpan(8, 8).SequenceEqual("WAVEfmt "u8));
        Assert.Equal(1, BitConverter.ToInt16(bytes, 20));
        Assert.Equal(1, BitConverter.ToInt16(bytes, 22));
        Assert.Equal(44100, BitConverter.ToInt32(bytes, 24));
        Assert.Equal(16, BitConverter.ToInt16(bytes, 34));
        Assert.True(bytes.AsSpan(36, 4).SequenceEqual("data"u8));
        Assert.Equal(bytes.Length - 44, BitConverter.ToInt32(bytes, 40));
        Assert.True(bytes.Length > 44);
    }

    [Fact]
    public void BadMp3LeavesNoPartialRecording()
    {
        var library = new AudioLibrary(folder.FullName);
        string input = Path.Combine(folder.FullName, "bad.mp3");
        File.WriteAllText(input, "not a recording");
        Assert.Throws<InvalidDataException>(() => library.Import(Bus.Effects, input));
        Assert.Equal(input, Assert.Single(Directory.GetFiles(folder.FullName, "*", SearchOption.AllDirectories)));
    }

    [Fact]
    public void RevisedDownloadDoesNotOverwriteAnEarlierTake()
    {
        var library = new AudioLibrary(folder.FullName);
        string input = Path.Combine(folder.FullName, "Ho.wav");
        File.WriteAllText(input, "first");
        string first = library.Import(Bus.Effects, input);
        Assert.Equal(first, library.Import(Bus.Effects, input));
        File.WriteAllText(input, "second");
        string second = library.Import(Bus.Effects, input);
        Assert.Equal("first", File.ReadAllText(first));
        Assert.Equal("second", File.ReadAllText(second));
        Assert.Equal("second", File.ReadAllText(input));
    }

    [Fact]
    public void ExistingAssignmentsSurviveRemovingDownloadsAndExportWithoutReimportingManagedFiles()
    {
        string manager = folder.CreateSubdirectory("manager").FullName;
        string path = Path.Combine(manager, "mix.json");
        var downloads = folder.CreateSubdirectory("Downloads");
        var mix = new LocalMix(manager);
        var slots = Enum.GetValues<Bus>().Select(bus => Slot.All(bus).First()).ToArray();
        foreach (var slot in slots)
        {
            string name = slot.Bus switch
            {
                Bus.Music => "Menu.wav",
                Bus.Ambience => "Room.ogg",
                Bus.Voices => "Voice.mp3",
                _ => "Effect.wav"
            };
            string file = Path.Combine(downloads.FullName, name);
            File.WriteAllText(file, slot.Key);
            mix[slot] = new(43, [file]);
        }
        string generated = Path.Combine(folder.CreateSubdirectory("manager/Generated-v2").FullName, "line.mp3");
        File.WriteAllText(generated, "take");
        var voice = Slot.All(Bus.Voices).Last();
        mix[voice] = new(80, [generated]);
        mix.Save(path);

        LocalMix.LoadManaged(path);
        downloads.Delete(true);
        var saved = LocalMix.Load(path);
        Assert.Equal(generated, Assert.Single(saved.Resolve(voice).Files));
        string export = folder.CreateSubdirectory("export").FullName;
        saved.Export(export);
        var game = new AudioSources(export);
        foreach (var slot in slots)
        {
            Assert.Equal(43, game.Level(slot));
            Assert.Equal(slot.Key, File.ReadAllText(Assert.Single(game.Resolve(slot).Files)));
        }
        string snapshot = File.ReadAllText(path);
        LocalMix.LoadManaged(path);
        Assert.Equal(snapshot, File.ReadAllText(path));
    }

    [Fact]
    public void MissingFilesRemainListedAndAreImportedWhenAvailable()
    {
        string path = Path.Combine(folder.FullName, "mix.json");
        string missing = Path.Combine(folder.FullName, "later.mp3");
        var slot = new Slot(Bus.Music, "Menu");
        new LocalMix().SaveAssignment(path, slot, new(0, [missing]));
        Assert.Equal(missing, Assert.Single(LocalMix.LoadManaged(path).Resolve(slot).Files));
        File.WriteAllText(missing, "restored");
        var source = LocalMix.LoadManaged(path).Resolve(slot);
        Assert.Equal(0, source.Level);
        Assert.NotEqual(missing, Assert.Single(source.Files));
    }
}
