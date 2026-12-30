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

        return Enum.GetValues<Sound>().Select(Effect).Append(Reward)
            .Concat(MenuMoves)
            .Concat(Enum.GetValues<Item>().Where(item => item != Item.None).Select(Call));
    }

    public static Slot Effect(Sound cue) => new(Bus.Effects, cue.ToString());
    public static Slot Call(Item item) => new(Bus.Effects, $"Call: {item}");
    public static readonly Slot Reward = new(Bus.Effects, "Reward");
    public static readonly IReadOnlyList<Slot> MenuMoves =
        [new(Bus.Effects, "Menu Heave"), new(Bus.Effects, "Menu Ho")];

    public bool IsSupplyCall => Bus == Bus.Effects && Name.StartsWith("Call: ", StringComparison.Ordinal);
    public bool IsCall => IsSupplyCall || Bus == Bus.Effects && Name == nameof(Sound.WaveStart);
    public bool SingleEffect => Bus == Bus.Effects && !IsCall;
    public bool HasFallback => Bus == Bus.Effects && !IsSupplyCall && !MenuMoves.Contains(this);

    private string Location(string root)
    {
        if (Cue is VoiceCue cue) return cue.Folder(root);
        if (Bus != Bus.Effects) return Path.Combine(root, Bus.ToString(), Name.ToLowerInvariant());
        if (IsCall) return Path.Combine(root, "Calls", IsSupplyCall ? Name[6..] : Name);
        return Path.Combine(root, "Effects", Name + ".wav");
    }

    public List<string> Defaults(string root)
    {
        string path = Location(root);
        if (SingleEffect) return File.Exists(path) ? [path] : [];
        if (!IsCall) return MusicLibrary.Discover(path);

        // A legacy single-file replacement still overrides the entire set.
        if (File.Exists(path + ".wav")) return [path + ".wav"];
        return CallPlaylist(path);
    }

    // Editing a call must also account for a playlist hidden by a legacy WAV.
    public IEnumerable<string> ProjectFiles(string root)
    {
        var files = Defaults(root);
        if (IsCall && File.Exists(Location(root) + ".wav"))
            return files.Concat(CallPlaylist(Location(root)));
        return files;
    }

    private static List<string> CallPlaylist(string path) =>
        MusicLibrary.Discover(path)
            .Where(file => Path.GetExtension(file).Equals(".wav", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase).ToList();

    public string ExportPath(string root, string file, int count)
    {
        string path = Location(root);
        if (SingleEffect) return path;
        if (IsCall && count == 1 && CallCaption(file) == null) return path + ".wav";
        return Path.Combine(path, Path.GetFileName(file));
    }

    // Only deliberately captioned files ("01 - Arrows up here!.wav") supply HUD text.
    public static string? CallCaption(string file)
    {
        string name = Path.GetFileNameWithoutExtension(file);
        if (name.Length <= 5 || !char.IsAsciiDigit(name[0]) || !char.IsAsciiDigit(name[1]) ||
            !name.AsSpan(2).StartsWith(" - ")) return null;
        string caption = name[5..].Trim();
        return caption.Length is > 0 and <= 32 && caption.All(c => c is >= ' ' and <= '~')
            ? caption : null;
    }
}

internal sealed record AudioSource(int Level, List<string> Files)
{
    public float Gain => Level / 100f;
}

// Only content beside the executable is read by the shipping game.
internal sealed class AudioSources(string root)
{
    public const string LevelsFile = "AudioLevels.json";
    private readonly Dictionary<string, int> levels = ReadLevels(root);

    public int Level(Slot slot) => levels.GetValueOrDefault(slot.Key, 100);
    public AudioSource Resolve(Slot slot) => new(Level(slot), slot.Defaults(root));

    internal static Dictionary<string, int> ReadLevels(string root, bool strict = false)
    {
        string path = Path.Combine(root, LevelsFile);
        if (!File.Exists(path)) return [];
        try
        {
            var saved = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(path));
            if (saved != null && saved.Values.All(level => level is >= 0 and <= 100)) return saved;
            throw new InvalidDataException($"Invalid audio levels: {path}");
        }
        catch (Exception ex) when (!strict && ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            return [];
        }
    }
}
