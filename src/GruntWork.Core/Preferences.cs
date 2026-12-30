using System.Text.Json;

namespace GruntWork.Core;

public readonly record struct Outfit(int Skin, int Hat, int Coat, int Trinket)
{
    public static Outfit Default(int i) => new(i, i % 4, i, i % 3);
    public bool Valid => Skin is >= 0 and < 6 && Hat is >= 0 and < 8 && Coat is >= 0 and < 6 && Trinket is >= 0 and < 4;
}

public sealed class Preferences
{
    [System.Text.Json.Serialization.JsonRequired]
    public int Version { get; init; } = 1;
    [System.Text.Json.Serialization.JsonRequired]
    public Outfit[] Profiles { get; init; } = Enumerable.Range(0, 6).Select(Outfit.Default).ToArray();
    public int Best { get; set; }
    public int EndlessBest { get; set; }
    public int RelaxedBest { get; set; }
    public Cheat Medals { get; set; }
    public int Record(bool relaxed) => relaxed ? RelaxedBest : EndlessBest;
    public bool Windowed { get; set; }
    public bool Quiet { get; set; }
    public bool ReducedMotion { get; set; }
    public bool Shake { get; set; } = true;
    public int ShakeStrength { get; set; } = 1;
    [System.Text.Json.Serialization.JsonIgnore]
    public int ShakeLevel => Shake ? ShakeStrength : 0;
    public int Volume { get; set; } = 7;
    public int MusicVolume { get; set; } = 5;
    public int DeadZone { get; set; } = 18;
    public static IReadOnlyList<int> HatWaves { get; } = [1, 3, 5, 10];
    [System.Text.Json.Serialization.JsonIgnore]
    public int Hats => 4 + HatWaves.Count(n => Best >= n);
    public bool Reward(int wave)
    {
        if (wave <= Best) return false;
        Best = wave;
        return true;
    }

    internal bool Valid => Version == 1 && Profiles is { Length: 6 } && Profiles.All(p => p.Valid && p.Hat < Hats)
        && Volume is >= 0 and <= 10 && MusicVolume is >= 0 and <= 10 && Best is >= 0 and <= 20 && DeadZone is >= 5 and <= 40
        && ShakeStrength is 1 or 2 && EndlessBest >= 0 && RelaxedBest >= 0 && (Medals & ~Achievements.Known) == 0;
}

public sealed class SaveFile(string folder)
{
    private readonly string path = Path.Combine(folder, "save.json");

    private static Preferences? Read(string file)
    {
        try
        {
            var data = JsonSerializer.Deserialize<Preferences>(File.ReadAllBytes(file));
            return data is { Valid: true } ? data : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    public Preferences Load() => Read(path) ?? Read(path + ".bak") ?? new();
    public bool Write(Preferences data)
    {
        if (!data.Valid) return false;
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(path + ".tmp", JsonSerializer.SerializeToUtf8Bytes(data));
            if (Read(path) != null) File.Replace(path + ".tmp", path, path + ".bak");
            else
            {
                File.Move(path + ".tmp", path, true);
                if (Read(path + ".bak") == null) File.Copy(path, path + ".bak", true);
            }
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
