using System.Text.Json;

namespace GruntWork.Game;

// Only the editor writes project content. The game and publish need no access to the private mix.
internal sealed class ProjectAudio(string root, string originals)
{
    private readonly Dictionary<string, int> originalLevels = AudioSources.ReadLevels(originals, strict: true);
    public string Root => root;

    public static ProjectAudio Find()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            string game = Path.Combine(directory.FullName, "src", "GruntWork.Game");
            if (File.Exists(Path.Combine(game, "GruntWork.Game.csproj")))
                return new(game, Path.Combine(directory.FullName, "tools", "AudioManager", "Originals"));
        }
        throw new DirectoryNotFoundException("Run Audio Manager from the Grunt Work repository using audio.cmd.");
    }

    public int? OriginalLevel(Slot slot) => originalLevels.TryGetValue(slot.Key, out int level) ? level : null;
    public string DefaultRoot(Slot slot) => originalLevels.ContainsKey(slot.Key) ? originals : root;

    private Dictionary<string, string> PlanClips(Slot slot, List<string>? files)
    {
        var copies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (files != null)
        {
            LocalMix.PlanCopies(copies, slot, root, files);
            return copies;
        }

        // Restore the original layout, including any legacy single-file override.
        string source = DefaultRoot(slot);
        foreach (string file in slot.ProjectFiles(source))
            copies.Add(Path.Combine(root, Path.GetRelativePath(source, file)), file);
        return copies;
    }

    // Keep the pre-edit default across launches, outside the game's content globs.
    private void RememberOriginal(Slot slot, int level)
    {
        if (originalLevels.ContainsKey(slot.Key)) return;
        foreach (string file in slot.ProjectFiles(root))
        {
            string backup = Path.Combine(originals, Path.GetRelativePath(root, file));
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            File.Copy(file, backup, true);
        }
        Directory.CreateDirectory(originals);
        string path = Path.Combine(originals, AudioSources.LevelsFile);
        var updated = new Dictionary<string, int>(originalLevels) { [slot.Key] = level };
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(updated));
        File.Move(path + ".tmp", path, true);
        originalLevels.Add(slot.Key, level);
    }

    public void Save(Slot slot, Assignment entry, bool filesChanged, Action saveMix)
    {
        var levels = AudioSources.ReadLevels(root, strict: true);
        int current = levels.GetValueOrDefault(slot.Key, 100);
        var copies = filesChanged ? PlanClips(slot, entry.Files) : [];
        RememberOriginal(slot, current);

        string staging = Directory.CreateDirectory(Path.Combine(originals, Path.GetRandomFileName())).FullName;
        var pending = new Dictionary<string, string>();
        var previous = new Dictionary<string, string>();
        bool committed = false;
        try
        {
            foreach (var (target, file) in copies)
            {
                string staged = Path.Combine(staging, Path.GetRandomFileName());
                File.Copy(file, staged);
                // An older replacement must still supersede the last PreserveNewest build.
                File.SetLastWriteTimeUtc(staged, DateTime.UtcNow);
                pending.Add(target, staged);
            }
            var existing = filesChanged ? slot.ProjectFiles(root).ToList() : [];
            if (current != entry.Level)
            {
                if (entry.Level == 100) levels.Remove(slot.Key);
                else levels[slot.Key] = entry.Level;
                string path = Path.Combine(root, AudioSources.LevelsFile);
                string staged = Path.Combine(staging, AudioSources.LevelsFile);
                string json = JsonSerializer.Serialize(levels, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(staged, json + Environment.NewLine);
                if (File.Exists(path)) existing.Add(path);
                pending.Add(path, staged);
            }

            foreach (string file in existing)
                previous.Add(file, Path.Combine(staging, Path.GetRandomFileName()));
            Install(previous, pending, saveMix);
            committed = true;
        }
        finally
        {
            // Never delete recovery files if rollback itself failed.
            if (committed || !previous.Values.Any(File.Exists))
            {
                try { Directory.Delete(staging, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static void Install(Dictionary<string, string> previous, Dictionary<string, string> pending, Action saveMix)
    {
        var installed = new List<string>();
        try
        {
            foreach (var (file, backup) in previous) File.Move(file, backup);
            foreach (var (target, staged) in pending)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(staged, target);
                installed.Add(target);
            }
            saveMix();
        }
        catch
        {
            foreach (string file in installed) File.Delete(file);
            foreach (var (file, backup) in previous)
                if (File.Exists(backup)) File.Move(backup, file);
            throw;
        }
    }
}
