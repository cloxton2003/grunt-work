# Optional importer for approved English calls. Run in Windows PowerShell.
param(
    [switch]$List,
    [switch]$Preview,
    [string]$Call
)

$ErrorActionPreference = 'Stop'
$config = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'Calls.psd1')
$voices = @{}
foreach ($token in Get-ChildItem 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens') {
    $name = (Get-ItemProperty ($token.PSPath + '\Attributes')).Name
    if (!$name -or $voices.ContainsKey($name)) { $name = $token.PSChildName }
    $voices[$name] = $token.Name
}

$assignments = foreach ($key in $config.Calls.Keys | Sort-Object) {
    $line = $config.Calls[$key]
    $name = if ($line.Voice) { $line.Voice } else { $config.DefaultVoice }
    [pscustomobject]@{ Call = $key; Voice = $name; Recording = $line.Recording; Text = $line.Text }
}
if ($List) {
    Write-Output "Installed voices: $($voices.Keys -join ', ')"
    $assignments | Select-Object Call, @{Name='Source'; Expression={if ($_.Recording) { $_.Recording } else { $_.Voice }}}, @{Name='Line'; Expression={$_.Text -replace '<[^>]+>', ''}}
    return
}
if ($Call) {
    $assignments = $assignments | Where-Object Call -eq $Call
    if (!$assignments) { throw "Unknown call '$Call'. Use -List for choices." }
}
foreach ($entry in $assignments) {
    if ($entry.Recording) {
        $path = Join-Path $PSScriptRoot "Recordings/$($entry.Recording)"
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Provide a commercially cleared recording at $path or use the audio manager to assign a WAV."
        }
        $entry.Recording = (Resolve-Path -LiteralPath $path).Path
        continue
    }
    if (!$voices.ContainsKey($entry.Voice)) { throw "Voice '$($entry.Voice)' unavailable. Use -List for choices." }
}

$destination = Join-Path $PSScriptRoot '../src/GruntWork.Game/Calls'
if ($Preview) { $destination = Join-Path $env:TEMP 'GruntWork-CallPreview' }
New-Item -ItemType Directory -Force $destination | Out-Null


if ($assignments.Recording) {
    $decoder = Join-Path $PSScriptRoot '../src/GruntWork.Game/bin/Release/net10.0/NLayer.dll'
    if (!(Test-Path $decoder)) { throw 'Run dotnet build -c Release first to provide NLayer.' }
    Add-Type -Path $decoder
}

Add-Type -TypeDefinition @"
using System;
using System.IO;
using System.Text;

public static class WarCry
{
    public static void Render(byte[] wave, string path, bool growl)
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
            mix[n] = (growl ? Math.Tanh(dry) : voice) * fade;
            peak = Math.Max(peak, Math.Abs(mix[n]));
            // Attack the order, then settle into a low growl on its last syllable.
            pos += growl ? .79 + .052 * Math.Sin(progress * Math.PI * 1.45) + .007 * Math.Sin(113 * t) : 1;
            n++;
        }
        Save(path, mix, n, peak, 22050);
    }

    public static void Import(float[] samples, int count, int channels, int rate, string path)
    {
        if (channels < 1 || channels > 2 || rate < 8000 || rate > 48000)
            throw new InvalidDataException("Unsupported recording format");
        var mono = new double[count / channels];
        double peak = 0;
        for (int i = 0; i < mono.Length; i++)
        {
            for (int c = 0; c < channels; c++)
                mono[i] += samples[i * channels + c] / channels;
            peak = Math.Max(peak, Math.Abs(mono[i]));
        }
        if (peak < .001) throw new InvalidDataException("Silent recording");
        // Leave a short margin around speech so the call starts promptly.
        int start = Math.Max(0, Array.FindIndex(mono, x => Math.Abs(x) > peak * .01) - rate / 20);
        int end = Math.Min(mono.Length, Array.FindLastIndex(mono, x => Math.Abs(x) > peak * .01) + rate / 10);
        Array.Copy(mono, start, mono, 0, end - start);
        Save(path, mono, end - start, peak, rate);
    }

    private static void Save(string path, double[] mix, int n, double peak, int rate)
    {
        int bytes = n * 2;
        using (var output = new BinaryWriter(File.Create(path)))
        {
            output.Write(Encoding.ASCII.GetBytes("RIFF"));
            output.Write(36 + bytes);
            output.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            output.Write(16); output.Write((short)1); output.Write((short)1);
            output.Write(rate); output.Write(rate * 2); output.Write((short)2); output.Write((short)16);
            output.Write(Encoding.ASCII.GetBytes("data")); output.Write(bytes);
            for (int i = 0; i < bytes / 2; i++)
                output.Write((short)(28400 * mix[i] / peak));
        }
    }
}
"@

foreach ($entry in $assignments) {
    $path = Join-Path $destination ($entry.Call + '.wav')
    if ($entry.Recording) {
        $mpeg = [NLayer.MpegFile]::new($entry.Recording)
        try {
            $samples = [float[]]::new($mpeg.Length / 4)
            $count = 0
            while ($count -lt $samples.Length) {
                $read = $mpeg.ReadSamples($samples, $count, $samples.Length - $count)
                if (!$read) { break }
                $count += $read
            }
            [WarCry]::Import($samples, $count, $mpeg.Channels, $mpeg.SampleRate, $path)
        } finally { $mpeg.Dispose() }
    } else {
        $voice = New-Object -ComObject SAPI.SpVoice
        $voice.Rate = $config.Rate
        $token = New-Object -ComObject SAPI.SpObjectToken
        $token.SetId($voices[$entry.Voice])
        $voice.Voice = $token
        $stream = New-Object -ComObject SAPI.SpMemoryStream
        $stream.Format.Type = 22
        $voice.AllowAudioOutputFormatChangesOnNextSet = $false
        $voice.AudioOutputStream = $stream
        $xml = '<pitch absmiddle="{0}">{1}</pitch>' -f $config.Pitch, $entry.Text
        $null = $voice.Speak($xml, 8)
        [WarCry]::Render($stream.GetData(), $path, $config.Growl)
    }
    Write-Output $path
    if ($Preview) {
        $player = New-Object System.Media.SoundPlayer $path
        try { $player.PlaySync() } finally { $player.Dispose() }
    }
}
