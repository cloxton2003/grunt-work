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
    public bool HasFallback => Bus == Bus.Effects && !IsSupplyCall && !MenuMoves.Contains(this);

    // Effects are single WAVs. All other slots are shuffled directories.
    public string Location(string root)
    {
        if (Cue is VoiceCue cue) return cue.Folder(root);
        if (Bus != Bus.Effects) return Path.Combine(root, Bus.ToString(), Name.ToLowerInvariant());
        if (IsSupplyCall) return Path.Combine(root, "Calls", Name[6..] + ".wav");
        return Path.Combine(root, Name == nameof(Sound.WaveStart) ? "Calls" : "Effects", Name + ".wav");
    }

    public List<string> Defaults(string root)
    {
        string path = Location(root);
        if (Bus == Bus.Effects) return File.Exists(path) ? [path] : [];
        return MusicLibrary.Discover(path);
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

    private static Dictionary<string, int> ReadLevels(string root)
    {
        string path = Path.Combine(root, LevelsFile);
        if (!File.Exists(path)) return [];
        try
        {
            var saved = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(path));
            return saved != null && saved.Values.All(level => level is >= 0 and <= 100) ? saved : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }
}
