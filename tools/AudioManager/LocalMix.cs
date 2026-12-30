using System.Text.Json;

namespace GruntWork.Game;

// Null uses the original game files; an empty playlist deliberately silences a scene.
internal sealed record Assignment(int Level = 100, List<string>? Files = null);

internal sealed class LocalMix
{
    private readonly Dictionary<string, Assignment> entries = [];
    private readonly string root;
    private readonly AudioSources defaults;
    private readonly ProjectAudio? project;

    public LocalMix(string? gameRoot = null, ProjectAudio? project = null)
    {
        this.project = project;
        root = project?.Root ?? gameRoot ?? AppContext.BaseDirectory;
        defaults = new(root);
    }

    public Assignment Default(Slot slot) => new(project?.OriginalLevel(slot) ?? defaults.Level(slot));

    public AudioSource Resolve(Slot slot)
    {
        var entry = this[slot];
        return new(entry.Level, entry.Files ?? slot.Defaults(project?.DefaultRoot(slot) ?? root));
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
            PlanCopies(copies, slot, directory, source.Files);
        }

        foreach (var (target, file) in copies)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
        File.WriteAllText(Path.Combine(directory, AudioSources.LevelsFile),
            JsonSerializer.Serialize(levels, new JsonSerializerOptions { WriteIndented = true }));
    }

    internal static void PlanCopies(Dictionary<string, string> copies, Slot slot, string directory, List<string> files)
    {
        foreach (var file in files)
        {
            string target = slot.ExportPath(directory, file, files.Count);
            if (!File.Exists(file)) throw new FileNotFoundException($"Missing {slot.Key} clip: {file}");
            if (!copies.TryAdd(target, file))
                throw new IOException($"Rename duplicate {slot.Key} clip: {Path.GetFileName(file)}");
        }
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

    public static LocalMix LoadManaged(string path, ProjectAudio? project = null)
    {
        var mix = Load(path, project);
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

    public static LocalMix Load(string path, ProjectAudio? project = null)
    {
        var mix = new LocalMix(project: project);
        if (!File.Exists(path)) return mix;
        var saved = JsonSerializer.Deserialize<Dictionary<string, Assignment>>(File.ReadAllText(path))
            ?? throw new InvalidDataException("Empty mix.");
        foreach (var slot in Enum.GetValues<Bus>().SelectMany(Slot.All))
        {
            if (!saved.TryGetValue(slot.Key, out var entry)) continue;
            if (entry == null || entry.Level is < 0 or > 100 ||
                slot.SingleEffect && entry.Files is { Count: not 1 } ||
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
        bool filesChanged = entry.Files != previous.Files;
        if (project != null && filesChanged && entry.Files != null)
        {
            // Existing game tracks may move when a call changes between single WAV and playlist.
            var library = new AudioLibrary(Path.GetDirectoryName(path)!);
            entry = entry with { Files = entry.Files.Select(file => library.Import(slot.Bus, file)).ToList() };
        }
        this[slot] = entry;
        try
        {
            if (project == null) Save(path);
            else project.Save(slot, entry, filesChanged, () => Save(path));
        }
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
