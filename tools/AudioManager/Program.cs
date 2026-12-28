using System.Windows.Forms;
using GruntWork.Game;

internal static class AudioManagerApp
{
    internal static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GruntWork", "AudioManager");
    internal static readonly string MixPath = Path.Combine(Folder, "mix.json");

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var mix = LocalMix.Load(MixPath);
            if (args.Contains("--audition"))
            {
                using var game = new Workshop([], new GruntWork.Core.SaveFile(Folder)) { Mix = mix };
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
