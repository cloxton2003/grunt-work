using System.Security.Cryptography;
using NLayer;

namespace GruntWork.Game;

internal static class EffectImport
{
    // Only the picker accepts MP3. Saved assignments and game exports always point to WAVs.
    public static string Prepare(string file, string managerFolder)
    {
        string extension = Path.GetExtension(file).ToLowerInvariant();
        if (extension == ".wav") return file;
        if (extension != ".mp3") throw new InvalidDataException("Choose a WAV or MP3 effect.");

        using var input = File.OpenRead(file);
        string hash = Convert.ToHexString(SHA256.HashData(input));
        string folder = Path.Combine(managerFolder, "ImportedEffects", hash);
        string target = Path.Combine(folder, Path.ChangeExtension(Path.GetFileName(file), ".wav"));
        if (File.Exists(target)) return target;

        input.Position = 0;
        Directory.CreateDirectory(folder);
        string temporary = Path.Combine(folder, Path.GetRandomFileName());
        try
        {
            WriteWave(input, temporary);
            File.Move(temporary, target);
            return target;
        }
        finally { File.Delete(temporary); }
    }

    private static void WriteWave(Stream input, string path)
    {
        using var audio = new MpegFile(input);
        int channels = audio.Channels;
        int rate = audio.SampleRate;
        if (channels is not (1 or 2) || rate is < 8000 or > 48000)
            throw new InvalidDataException("Unsupported MP3 channel count or sample rate.");

        using var output = new BinaryWriter(File.Open(path, FileMode.CreateNew));
        output.Write("RIFF"u8);
        output.Write(0); // Fill in both lengths after decoding, rather than trusting MP3 metadata.
        output.Write("WAVEfmt "u8);
        output.Write(16);
        output.Write((short)1); // PCM
        output.Write((short)1); // Mono for in-game positional panning
        output.Write(rate);
        output.Write(rate * sizeof(short));
        output.Write((short)sizeof(short));
        output.Write((short)16);
        output.Write("data"u8);
        output.Write(0);

        float[] samples = new float[8192];
        int count;
        while ((count = audio.ReadSamples(samples, 0, samples.Length)) > 0)
        {
            if (count % channels != 0) throw new InvalidDataException("Incomplete MP3 sample frame.");
            for (int i = 0; i < count; i += channels)
            {
                float mono = channels == 1 ? samples[i] : (samples[i] + samples[i + 1]) * .5f;
                output.Write((short)(Math.Clamp(mono, -1f, 1f) * short.MaxValue));
            }
        }

        int bytes = checked((int)output.BaseStream.Position - 44);
        if (bytes == 0) throw new InvalidDataException("The MP3 contains no playable samples.");
        output.Seek(4, SeekOrigin.Begin);
        output.Write(36 + bytes);
        output.Seek(40, SeekOrigin.Begin);
        output.Write(bytes);
    }
}
