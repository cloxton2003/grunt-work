# Offline source for the bundled English calls. Windows PowerShell, SAPI David.
$ErrorActionPreference = 'Stop'
$destination = Join-Path $PSScriptRoot '../src/GruntWork.Game/Calls'
New-Item -ItemType Directory -Force $destination | Out-Null
$token = New-Object -ComObject SAPI.SpObjectToken
$token.SetId('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\TTS_MS_EN-US_DAVID_11.0')
$voice = New-Object -ComObject SAPI.SpVoice
$voice.Voice = $token
$voice.Rate = 2

Add-Type -TypeDefinition @"
using System;
using System.IO;
using System.Text;

public static class WarCry
{
    public static void Render(byte[] wave, string path)
    {
        // SAPI mono PCM, 22050 Hz. Trim the voice's long sentence pauses.
        var samples = new short[wave.Length / 2];
        Buffer.BlockCopy(wave, 0, samples, 0, wave.Length);
        int start = Math.Max(0, Array.FindIndex(samples, s => Math.Abs((int)s) > 160) - 500);
        int end = Math.Min(samples.Length, Array.FindLastIndex(samples, s => Math.Abs((int)s) > 160) + 900);
        if (end <= start + 1500) throw new InvalidDataException("Empty voice");

        // Drop formants, pitch down into a bark and double with a rougher throat.
        var mix = new double[2 * samples.Length + 4000];
        double pos = start;
        int n = 0;
        while (pos < end - 1)
        {
            double t = n / 22050.0;
            double progress = (pos - start) / (end - start);
            int k = (int)pos;
            double voice = samples[k] + (pos - k) * (samples[k + 1] - samples[k]);
            double rasp = 1 + .22 * Math.Sin(2 * Math.PI * 41 * t);
            double bark = Math.Tanh(voice * rasp / 5600);
            mix[n] += bark;
            mix[430 + (int)(n * 1.028)] += .32 * bark;
            mix[n + 1530] += .13 * bark;
            mix[n + 2730] += .065 * bark;
            pos += .82 + .09 * Math.Sin(progress * Math.PI * 1.5) + .012 * Math.Sin(169 * t);
            n++;
        }
        int bytes = (n + 2730) * 2;
        using (var output = new BinaryWriter(File.Create(path)))
        {
            output.Write(Encoding.ASCII.GetBytes("RIFF"));
            output.Write(36 + bytes);
            output.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            output.Write(16); output.Write((short)1); output.Write((short)1);
            output.Write(22050); output.Write(44100); output.Write((short)2); output.Write((short)16);
            output.Write(Encoding.ASCII.GetBytes("data")); output.Write(bytes);
            for (int i = 0; i < bytes / 2; i++)
                output.Write((short)(30000 * Math.Tanh(mix[i])));
        }
    }
}
"@

$lines = @{
    Arrows = 'More arrows!'
    Ore = 'Get me ore!'
    Log = 'More wood!'
    Iron = 'Bring iron!'
    Kit = 'Repair the gate!'
    Tar = 'Need tar!'
    Oil = 'Bring the oil!'
}
foreach ($entry in $lines.GetEnumerator()) {
    $stream = New-Object -ComObject SAPI.SpMemoryStream
    $stream.Format.Type = 22
    $voice.AudioOutputStream = $stream
    $null = $voice.Speak($entry.Value)
    [WarCry]::Render($stream.GetData(), (Join-Path $destination ($entry.Key + '.wav')))
}

