using Microsoft.Xna.Framework.Audio;
using NLayer;
using NVorbis;

namespace GruntWork.Game;

// Stream compressed music through the same MonoGame mixer as the effects.
internal sealed class MusicTrack : IDisposable
{
    private readonly Stream file;
    private SoundEffect? wave;
    private SoundEffectInstance voice;
    private DynamicSoundEffectInstance? stream;
    private IDisposable? decoder;
    private Func<float[], int, int, int>? read;
    private float[] samples = [];
    private byte[] pcm = [];
    private int samplesPerSecond;
    private bool ended;
    private float bufferedSeconds;
    public string Path { get; }
    public float Gain { get; private set; }
    public float Remaining => ended ? bufferedSeconds : float.PositiveInfinity;

    public MusicTrack(string path) : this(path, File.OpenRead(path)) { }

    public MusicTrack(string path, Stream file)
    {
        Path = path;
        this.file = file;
        try
        {
            switch (System.IO.Path.GetExtension(path).ToLowerInvariant())
            {
                case ".wav":
                    wave = SoundEffect.FromStream(file);
                    voice = wave.CreateInstance();
                    bufferedSeconds = (float)wave.Duration.TotalSeconds;
                    ended = true;
                    break;
                case ".ogg":
                    var vorbis = new VorbisReader(file, false);
                    decoder = vorbis;
                    voice = OpenStream(vorbis.SampleRate, vorbis.Channels, vorbis.ReadSamples);
                    break;
                default:
                    var mpeg = new MpegFile(file);
                    decoder = mpeg;
                    voice = OpenStream(mpeg.SampleRate, mpeg.Channels, mpeg.ReadSamples);
                    break;
            }
            voice.Volume = 0;
            voice.Play();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private DynamicSoundEffectInstance OpenStream(int rate, int channels, Func<float[], int, int, int> reader)
    {
        if (channels is not (1 or 2) || rate is < 8000 or > 48000) throw new InvalidDataException();
        samplesPerSecond = rate * channels;
        samples = new float[rate / 10 * channels];
        pcm = new byte[samples.Length * sizeof(short)];
        read = reader;
        stream = new(rate, (AudioChannels)channels);
        Fill();
        if (stream.PendingBufferCount == 0) throw new InvalidDataException();
        return stream;
    }

    private void Fill()
    {
        if (stream == null || read == null) return;
        while (!ended && stream.PendingBufferCount < 18)
        {
            int count = read(samples, 0, samples.Length);
            if (count == 0)
            {
                ended = true;
                break;
            }
            var output = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(pcm.AsSpan());
            for (int i = 0; i < count; i++)
                output[i] = (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue);
            stream.SubmitBuffer(pcm, 0, count * sizeof(short));
            bufferedSeconds = (stream.PendingBufferCount - 1) * samples.Length / (float)samplesPerSecond
                + count / (float)samplesPerSecond;
        }
    }

    public bool Update(float seconds, float volume, float gainChange)
    {
        bufferedSeconds -= seconds;
        Fill();
        Gain = Math.Clamp(Gain + gainChange, 0, 1);
        voice.Volume = Gain * volume;
        return voice.State == SoundState.Playing && (stream == null || stream.PendingBufferCount > 0);
    }

    public void Dispose()
    {
        if (stream != null) stream.Dispose();
        else voice?.Dispose();
        wave?.Dispose();
        decoder?.Dispose();
        file.Dispose();
    }
}
