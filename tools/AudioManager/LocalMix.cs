using System.Text.Json;

namespace GruntWork.Game;

// Null uses the game's current files; an empty playlist deliberately silences a scene.
internal sealed record Assignment(int Level = 100, List<string>? Files = null);

internal sealed class LocalMix
{
    private readonly Dictionary<string, Assignment> entries = [];
    private readonly string root;
    private readonly AudioSources defaults;

    public LocalMix(string? gameRoot = null)
    {
        root = gameRoot ?? AppContext.BaseDirectory;
        defaults = new(root);
    }

    public Assignment Default(Slot slot) => new(defaults.Level(slot));

    public AudioSource Resolve(Slot slot)
    {
        var entry = this[slot];
        return new(entry.Level, entry.Files ?? slot.Defaults(root));
    }

    public void Export(string directory)
    {
        if (Directory.EnumerateFileSystemEntries(directory).Any())
            throw new IOException("Choose an empty folder so the export cannot overwrite or mix in old audio.");

        var levels = new Dictionary<string, int>();
        var copies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var slot in Enum.GetValues<Bus>().SelectMany(Slot.All))
        {
            var source = Resolve(slot);
            if (source.Level != 100) levels.Add(slot.Key, source.Level);
            if (source.Level == 0) continue;
            foreach (var file in source.Files)
            {
                string target = slot.Location(directory);
                if (slot.Bus != Bus.Effects) target = Path.Combine(target, Path.GetFileName(file));
                if (!File.Exists(file)) throw new FileNotFoundException($"Missing {slot.Key} clip: {file}");
                if (!copies.TryAdd(target, file))
                    throw new IOException($"Rename duplicate {slot.Key} clip: {Path.GetFileName(file)}");
            }
        }

        foreach (var (target, file) in copies)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
        File.WriteAllText(Path.Combine(directory, AudioSources.LevelsFile),
            JsonSerializer.Serialize(levels, new JsonSerializerOptions { WriteIndented = true }));
    }

    public Assignment this[Slot slot]
    {
        get => entries.GetValueOrDefault(slot.Key) ?? Default(slot);
        set
        {
            if (value == Default(slot)) entries.Remove(slot.Key);
            else entries[slot.Key] = value;
        }
    }

    public static LocalMix LoadManaged(string path)
    {
        var mix = Load(path);
        var library = new AudioLibrary(Path.GetDirectoryName(path)!);
        bool changed = false;
        foreach (var slot in Enum.GetValues<Bus>().SelectMany(Slot.All))
        {
            if (mix[slot].Files is not { } files) continue;
            for (int i = 0; i < files.Count; i++)
            {
                // Keep missing references visible for repair and retry them on the next launch.
                if (library.IsManaged(files[i]) || !File.Exists(files[i])) continue;
                files[i] = library.Import(slot.Bus, files[i]);
                changed = true;
            }
        }
        if (changed) mix.Save(path);
        return mix;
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
