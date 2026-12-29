using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GruntWork.Core;

namespace GruntWork.Game;

internal sealed record VoiceProfile(string Notes, CastingVoice? Voice, string Model, Dictionary<VoiceMoment, string> Scripts)
{
    public const string DefaultModel = "eleven_multilingual_v2";
    public static readonly string[] Models = [DefaultModel, "eleven_v3", "eleven_flash_v2_5"];

    public void Validate(Recruit recruit)
    {
        if (Notes == null || Voice is { Valid: false } || !Models.Contains(Model) || Scripts == null ||
            Enum.GetValues<VoiceMoment>().Any(moment => Scripts.GetValueOrDefault(moment) == null))
            throw new InvalidDataException($"Invalid voice profile for {recruit.Name}.");
    }
}

internal sealed record Take(VoiceCue Cue, CastingVoice Voice, string Model, string Text, string Path, bool Cached);

internal sealed class VoiceProject(string mixPath, LocalMix mix, string gameRoot)
{
    private readonly string root = Path.GetDirectoryName(mixPath)!;
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true, Converters = { new JsonStringEnumConverter<VoiceMoment>() }
    };

    // Identical scripts must never hit the old free-tier take cache.
    public string Generated => Path.Combine(root, "Generated-v2");
    private string ProfilePath(Recruit recruit) => Path.Combine(root, "Profiles", recruit.Name + ".json");

    public VoiceProfile Load(Recruit recruit)
    {
        string path = ProfilePath(recruit);
        if (!File.Exists(path)) return VoiceScripts.For(recruit);
        var profile = JsonSerializer.Deserialize<VoiceProfile>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException($"Empty voice profile for {recruit.Name}.");
        profile.Validate(recruit);
        return profile;
    }

    public void Save(Recruit recruit, VoiceProfile profile)
    {
        profile.Validate(recruit);
        var file = new FileInfo(ProfilePath(recruit));
        file.Directory!.Create();
        File.WriteAllText(file.FullName + ".tmp", JsonSerializer.Serialize(profile, Options));
        File.Move(file.FullName + ".tmp", file.FullName, true);
    }

    public static IEnumerable<string> Lines(string script) =>
        script.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal);

    public List<Take> Plan(IEnumerable<Recruit> recruits, VoiceMoment? moment, string? onlyLine = null)
    {
        var plan = new List<Take>();
        foreach (var recruit in recruits)
        {
            var profile = Load(recruit);
            if (profile.Voice is not { } voice) continue;
            foreach (var cue in VoiceCue.For(recruit))
            {
                if (moment != null && cue.Moment != moment) continue;
                var script = profile.Scripts[cue.Moment];
                foreach (string line in Lines(script))
                {
                    if (onlyLine != null && line != onlyLine) continue;
                    // A stable name makes a partially completed batch resumable without a second ledger.
                    string identity = $"{voice.Id}\n{profile.Model}\n{line}";
                    string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..16];
                    string label = new(line.Where(c => char.IsLetterOrDigit(c) || c == ' ').Take(48).ToArray());
                    string path = Path.Combine(cue.Folder(Generated), $"{label.Trim()}-{hash}.mp3");
                    bool cached = File.Exists(path);
                    if (cached && mix[Slot.Voice(cue)].Files?.Contains(path, StringComparer.OrdinalIgnoreCase) == true)
                        continue;
                    plan.Add(new(cue, voice, profile.Model, line, path, cached));
                }
            }
        }
        return plan;
    }

    public async Task Record(Take take, ElevenLabs? api, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var file = new FileInfo(take.Path);
        if (!file.Exists)
        {
            if (take.Cached) throw new IOException("A cached take was moved. Review the batch again.");
            if (api == null) throw new InvalidOperationException("Connect to ElevenLabs to generate new takes.");
            file.Directory!.Create();
            // Stopping a paid request mid-flight risks losing a billed take. Stop between lines instead.
            var bytes = await api.Speak(take.Voice, take.Model, take.Text, CancellationToken.None);
            await File.WriteAllBytesAsync(take.Path + ".tmp", bytes);
            File.Move(take.Path + ".tmp", take.Path);
        }

        var slot = Slot.Voice(take.Cue);
        var previous = mix[slot];
        var paths = previous.Files ?? slot.Defaults(gameRoot);
        if (paths.Contains(take.Path, StringComparer.OrdinalIgnoreCase)) return;
        mix.SaveAssignment(mixPath, slot, previous with { Files = [.. paths, take.Path] });
    }
}
