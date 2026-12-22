# Offline source for the bundled English calls. Windows PowerShell, SAPI David.
$ErrorActionPreference = 'Stop'
$destination = Join-Path $PSScriptRoot '../src/GruntWork.Game/Calls'
New-Item -ItemType Directory -Force $destination | Out-Null
$token = New-Object -ComObject SAPI.SpObjectToken
$token.SetId('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\TTS_MS_EN-US_DAVID_11.0')
$voice = New-Object -ComObject SAPI.SpVoice
$voice.Voice = $token
$voice.Rate = 1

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

        // A close, dry voice. Keep the consonants clear of the overdriven chest
        // resonance; a delayed second voice makes short orders hard to distinguish.
        var mix = new double[2 * samples.Length];
        var noise = new Random(17);
        double chest = 0, body = 0, air = 0, envelope = 0, peak = .01;
        double pos = start;
        int n = 0;
        while (pos < end - 1)
        {
            double t = n / 22050.0;
            double progress = (pos - start) / (end - start);
            int k = (int)pos;
            double voice = (samples[k] + (pos - k) * (samples[k + 1] - samples[k])) / 10000;
            chest += .075 * (voice - chest);
            body += .38 * (voice - body);
            air += .32 * (noise.NextDouble() * 2 - 1 - air);
            envelope = Math.Max(Math.Abs(chest), envelope * .997);
            double grit = Math.Tanh(3.4 * chest + 1.6 * body) * (1 + .35 * air);
            double breath = .23 * air * Math.Min(1, envelope * 3);
            double dry = .74 * voice + .56 * grit + .52 * (voice - body) + breath;
            double fade = Math.Min(1, Math.Min(pos - start, end - pos) / 160);
            mix[n] = Math.Tanh(dry) * fade;
            peak = Math.Max(peak, Math.Abs(mix[n]));
            // Attack the order, then settle into a low growl on its last syllable.
            pos += .79 + .052 * Math.Sin(progress * Math.PI * 1.45) + .007 * Math.Sin(113 * t);
            n++;
        }
        int bytes = n * 2;
        using (var output = new BinaryWriter(File.Create(path)))
        {
            output.Write(Encoding.ASCII.GetBytes("RIFF"));
            output.Write(36 + bytes);
            output.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            output.Write(16); output.Write((short)1); output.Write((short)1);
            output.Write(22050); output.Write(44100); output.Write((short)2); output.Write((short)16);
            output.Write(Encoding.ASCII.GetBytes("data")); output.Write(bytes);
            for (int i = 0; i < bytes / 2; i++)
                output.Write((short)(28400 * mix[i] / peak));
        }
    }
}
"@

$lines = @{
    WaveStart = '<pitch absmiddle="1"><emph>Enemies</emph></pitch> at the <pitch absmiddle="-3"><emph>gate!</emph></pitch>'
    Arrows = 'Quivers <emph>empty!</emph>'
    Ore = 'Dig up <emph>ore!</emph>'
    Log = 'Chop more <emph>wood!</emph>'
    Iron = 'Haul that <emph>iron!</emph>'
    Kit = '<emph>Patch</emph> the gate!'
    Tar = 'Fetch the <emph>tar!</emph>'
    Oil = 'Bring the <emph>oil!</emph>'
}
foreach ($entry in $lines.GetEnumerator()) {
    $stream = New-Object -ComObject SAPI.SpMemoryStream
    $stream.Format.Type = 22
    $voice.AudioOutputStream = $stream
    $null = $voice.Speak(('<pitch absmiddle="-2">' + $entry.Value + '</pitch>'), 8)
    [WarCry]::Render($stream.GetData(), (Join-Path $destination ($entry.Key + '.wav')))
}

