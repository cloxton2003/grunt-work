using GruntWork.Game;

namespace GruntWork.Tests;

public sealed class EffectImportTests : IDisposable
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
        string wave = EffectImport.Prepare(input, folder.FullName);
        Assert.Equal("Heave.wav", Path.GetFileName(wave));
        Assert.Equal(wave, EffectImport.Prepare(input, folder.FullName));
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
    public void WavePassesThroughAndBadMp3LeavesNoPartialRecording()
    {
        string wave = Path.Combine(folder.FullName, "Ho.wav");
        Assert.Equal(wave, EffectImport.Prepare(wave, folder.FullName));
        string input = Path.Combine(folder.FullName, "bad.mp3");
        File.WriteAllText(input, "not a recording");
        Assert.Throws<InvalidDataException>(() => EffectImport.Prepare(input, folder.FullName));
        Assert.Equal(input, Assert.Single(Directory.GetFiles(folder.FullName, "*", SearchOption.AllDirectories)));
    }
}
