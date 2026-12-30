using System.Windows.Forms;
using GruntWork.Game;

internal static class AudioManagerApp
{
    internal static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GruntWork", "AudioManager");
    // Do not carry pre-commercial assignments into the new editor or its test game.
    internal static readonly string MixPath = Path.Combine(Folder, "mix-v2.json");

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var project = ProjectAudio.Find();
            LocalMix mix;
            try { mix = LocalMix.LoadManaged(MixPath, project); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                mix = LocalMix.Load(MixPath, project);
                MessageBox.Show($"Could not copy existing audio into the library. Keep your original files and retry on next launch.\n\n{ex.Message}",
                    "Grunt Work audio manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (args.Contains("--audition"))
            {
                using var game = new Workshop([], new GruntWork.Core.SaveFile(Folder)) { ResolveAudio = mix.Resolve };
                game.Window.Title = "Grunt Work - local audio test";
                game.Run();
                return;
            }
            Application.Run(new ManagerForm(mix));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"{ex.Message}\n\nLocal mix: {MixPath}", "Grunt Work audio manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
