using GruntWork.Core;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

// Steamworks bulk import uses separate definition and localization files, plus icons by API name.
internal static class SteamMedalExport
{
    public static void Write(GraphicsDevice device, Ink ink, Picture picture)
    {
        string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "grunt-achievements")).FullName;
        using var definitions = File.CreateText(Path.Combine(folder, "achievements-definitions.csv"));
        using var localization = File.CreateText(Path.Combine(folder, "achievements-localization.csv"));
        definitions.WriteLine("api_name,setid,permission,spoiler,archived,progress_stat_name,progress_stat_min,progress_stat_max");
        localization.WriteLine("api_name,field,english");
        using var icon = new RenderTarget2D(device, 256, 256);
        foreach (var entry in Achievements.All)
        {
            string id = MedalSync.ApiName(entry);
            definitions.WriteLine($"{id},,Client,false,false,,,");
            localization.WriteLine($"{id},name,{Quote(entry.Name)}");
            localization.WriteLine($"{id},description,{Quote(entry.Goal)}");

            device.SetRenderTarget(icon);
            ink.Begin(resolution: 4);
            ink.Box(0, 0, 64, 64, Ink.Black);
            ink.Panel(0, 0, 64, 64, Ink.Brass, Ink.Slate);
            picture.MedalIcon(entry, 32, 28, true);
            ink.End();
            device.SetRenderTarget(null);
            using var file = File.Create(Path.Combine(folder, $"{id}_ACHIEVED.png"));
            icon.SaveAsPng(file, icon.Width, icon.Height);
        }
    }

    private static string Quote(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
}
