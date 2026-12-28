using System.Text.Json;
using GruntWork.Core;

namespace GruntWork.Game;

internal enum Bus { Music, Effects, Ambience, Voices }

internal sealed record Slot(Bus Bus, string Name, VoiceCue? Cue = null)
{
    public string Key => Cue is VoiceCue cue ? $"Voices/{cue.Character.Name}/{cue.Moment}" : $"{Bus}/{Name}";
    public override string ToString() => Name;

    public static Slot Voice(VoiceCue cue) => new(Bus.Voices, cue.Moment switch
    {
        VoiceMoment.Selection => "Selection (Ready)",
        VoiceMoment.LevelUp => "Level up",
        VoiceMoment.Victory => "Victory",
        VoiceMoment.Field => "Field chatter",
        _ => throw new ArgumentOutOfRangeException(nameof(cue))
    }, cue);

    public static IEnumerable<Slot> All(Bus bus)
    {
        if (bus == Bus.Voices) return VoiceCue.All.Select(Voice);
        if (bus != Bus.Effects)
            return Enum.GetNames<MusicScene>().Select(name => new Slot(bus, name));

        return Enum.GetNames<Sound>().Append("Reward")
            .Concat(Enum.GetValues<Item>().Where(item => item != Item.None).Select(item => $"Call: {item}"))
            .Select(name => new Slot(bus, name));
    }

    public List<string> Defaults(string root)
    {
        if (Bus is Bus.Music or Bus.Voices)
        {
            string folder = Cue?.Folder(root) ?? Path.Combine(root, "Music", Name.ToLowerInvariant());
            return Directory.Exists(folder) ? MusicLibrary.Discover(folder) : [];
        }
        if (Bus == Bus.Effects && (Name == nameof(Sound.WaveStart) || Name.StartsWith("Call: ")))
        {
            string path = Path.Combine(root, "Calls", Name.Replace("Call: ", "") + ".wav");
            if (File.Exists(path)) return [path];
        }
        return [];
    }
}

// Null uses the game's current files; an empty playlist deliberately silences a scene.
internal sealed record Assignment(int Level = 100, List<string>? Files = null);

internal sealed class LocalMix
{
    private readonly Dictionary<string, Assignment> entries = [];

    public Assignment this[Slot slot]
    {
        get => entries.GetValueOrDefault(slot.Key) ?? new();
        set
        {
            if (value == new Assignment()) entries.Remove(slot.Key);
            else entries[slot.Key] = value;
        }
    }

    public static LocalMix Load(string path)
    {
        var mix = new LocalMix();
        if (!File.Exists(path)) return mix;
        var saved = JsonSerializer.Deserialize<Dictionary<string, Assignment>>(File.ReadAllText(path))
            ?? throw new InvalidDataException("Empty mix.");
        foreach (var slot in Enum.GetValues<Bus>().SelectMany(Slot.All))
        {
            if (!saved.TryGetValue(slot.Key, out var entry)) continue;
            if (entry == null || entry.Level is < 0 or > 100 ||
                slot.Bus == Bus.Effects && entry.Files is { Count: not 1 } ||
                entry.Files?.Any(file => string.IsNullOrWhiteSpace(file) || !Path.IsPathFullyQualified(file) ||
                    !Supported(slot.Bus, file)) == true)
                throw new InvalidDataException($"Invalid audio assignment: {slot.Key}");
            mix[slot] = entry;
        }
        return mix;
    }

    internal static bool Supported(Bus bus, string file) => Path.GetExtension(file).ToLowerInvariant() switch
    {
        ".wav" => true,
        ".ogg" or ".mp3" => bus != Bus.Effects,
        _ => false
    };

    public void SaveAssignment(string path, Slot slot, Assignment entry)
    {
        var previous = this[slot];
        this[slot] = entry;
        try { Save(path); }
        catch
        {
            this[slot] = previous;
            throw;
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(path + ".tmp", path, true);
    }
}
