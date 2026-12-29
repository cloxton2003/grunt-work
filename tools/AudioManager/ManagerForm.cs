using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GruntWork.Core;
using GruntWork.Game;
using FrameworkDispatcher = Microsoft.Xna.Framework.FrameworkDispatcher;

internal sealed class ManagerForm : Form
{
    private readonly LocalMix mix;
    private readonly VoiceProject voiceProject;
    private readonly ElevenLabsAccount account = new(AudioManagerApp.Folder);
    private readonly Button studio = new() { Text = "ElevenLabs…", Visible = false };
    private readonly Label profile = new() { Visible = false, AutoEllipsis = true, UseMnemonic = false };
    private readonly ComboBox buses = new() { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Channel" };
    private readonly RecruitPortraits portraits = new();
    private Recruit recruit = Roster.All[0];
    private readonly Button characters = new() { Visible = false, TextImageRelation = TextImageRelation.ImageBeforeText };
    private readonly ListBox slots = new() { AccessibleName = "Scene or cue" };
    private readonly ListBox files = new() { HorizontalScrollbar = true, AccessibleName = "Audio files" };
    private readonly Label source = new() { AutoEllipsis = true };
    private readonly Label status = new();
    private readonly Label percentage = new();
    private readonly TrackBar level = new() { Maximum = 100, TickFrequency = 10, AccessibleName = "Level in percent" };
    private readonly Button add = new();
    private readonly Button remove = new() { Text = "Remove" };
    private readonly Button play = new() { Text = "Play" };
    private readonly Dictionary<Bus, Preview> playing = [];
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 30 };
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private Foley? foley;
    private Slot Selected => (Slot)slots.SelectedItem!;
    private List<string> paths = [];

    public ManagerForm(LocalMix mix)
    {
        this.mix = mix;
        voiceProject = new(AudioManagerApp.MixPath, mix, AppContext.BaseDirectory);
        Text = "Grunt Work  /  Audio manager";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(860, 520);
        MinimumSize = Size;
        StartPosition = FormStartPosition.CenterScreen;
        var right = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        var stretch = right | AnchorStyles.Bottom;
        var bottom = AnchorStyles.Bottom | AnchorStyles.Left;
        Place(new Label { Text = "LOCAL MIX    /    Test here or export a copy for review." }, 20, 18, 810, 27, right);
        Place(buses, 20, 58, 210, 32);
        Place(characters, 20, 100, 210, 74).Click += (_, _) => Attempt(ChooseRecruit);
        Place(slots, 20, 100, 210, 340, stretch & ~AnchorStyles.Right);
        Place(profile, 20, 282, 210, 158, stretch & ~AnchorStyles.Right);
        Place(source, 252, 60, 585, 30, right);
        Place(files, 252, 100, 585, 180, stretch);
        Place(add, 252, 285, 120, 36, bottom);
        Place(remove, 380, 285, 100, 36, bottom);
        Place(new Button { Text = "Reset to game" }, 488, 285, 145, 36, bottom).Click += (_, _) => Change(mix.Default(Selected));
        Place(studio, 652, 285, 185, 36, AnchorStyles.Bottom | AnchorStyles.Right).Click += (_, _) => Attempt(OpenStudio);
        Place(new Label { Text = "Level" }, 252, 341, 60, 30, bottom);
        Place(level, 312, 335, 425, 45, bottom | AnchorStyles.Right);
        Place(percentage, 754, 341, 80, 30, AnchorStyles.Bottom | AnchorStyles.Right);
        Place(play, 252, 393, 95, 36, bottom);
        Place(new Button { Text = "Stop all" }, 355, 393, 100, 36, bottom).Click += (_, _) => StopAll();
        Place(new Button { Text = "Export mix..." }, 465, 393, 150, 36, bottom).Click += (_, _) => Attempt(Export);
        Place(new Button { Text = "Launch test game" }, 652, 393, 185, 36, AnchorStyles.Bottom | AnchorStyles.Right)
            .Click += (_, _) => Attempt(Launch);
        Place(status, 20, 450, 817, 55, bottom | AnchorStyles.Right);
        status.Text = "Edits save automatically. Play one file per channel together. Relaunch the test game after edits.";

        buses.SelectedIndexChanged += (_, _) => RefreshSlots();
        slots.SelectedIndexChanged += (_, _) => { if (slots.SelectedItem != null) RefreshSlot(); };
        files.SelectedIndexChanged += (_, _) => ShowSource();
        files.DoubleClick += (_, _) => play.PerformClick();
        add.Click += (_, _) => Attempt(Choose);
        remove.Click += (_, _) =>
        {
            if (Selected.Bus == Bus.Effects)
            {
                Change(mix[Selected] with { Files = null });
                return;
            }
            var remaining = paths.ToList();
            remaining.RemoveAt(files.SelectedIndex);
            Change(mix[Selected] with { Files = remaining });
        };
        level.ValueChanged += (_, _) =>
        {
            var slot = Selected;
            if (level.Value != mix[slot].Level) Save(mix[slot] with { Level = level.Value });
            if (playing.TryGetValue(slot.Bus, out var preview) && preview.Slot == slot)
                preview.Level = level.Value / 100f;
            percentage.Text = $"{level.Value}%";
        };
        play.Click += (_, _) => Attempt(Play);
        timer.Tick += (_, _) => Attempt(TickAudio);
        buses.DataSource = Enum.GetValues<Bus>();
    }

    private T Place<T>(T control, int x, int y, int width, int height,
        AnchorStyles anchor = AnchorStyles.Top | AnchorStyles.Left) where T : Control
    {
        control.SetBounds(x, y, width, height);
        control.Anchor = anchor;
        Controls.Add(control);
        return control;
    }

    private void RefreshSlots()
    {
        if (buses.SelectedItem is not Bus bus) return;
        bool voices = bus == Bus.Voices;
        characters.Visible = studio.Visible = profile.Visible = voices;
        slots.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        if (!voices) slots.Anchor |= AnchorStyles.Bottom;
        int top = voices ? characters.Bottom + 6 : characters.Top;
        slots.SetBounds(slots.Left, top, slots.Width, (voices ? profile.Top : status.Top) - top - 10);
        slots.DataSource = voices
            ? VoiceCue.For(recruit).Select(Slot.Voice).ToList()
            : Slot.All(bus).ToList();
        if (voices) ShowProfile();
    }

    private void ChooseRecruit()
    {
        using var picker = new RecruitPicker(recruit, portraits, account.Voices);
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        Stop(Bus.Voices);
        recruit = picker.Selected;
        RefreshSlots();
    }

    private void ShowProfile()
    {
        characters.Text = $"{recruit.Name}\nChoose recruit…";
        try
        {
            characters.Image = portraits.For(recruit);
            var saved = voiceProject.Load(recruit);
            var suggestion = CastingSuggestion.For(recruit, account.Voices);
            profile.Text = $"Suggested: {suggestion.Label}\r\nAssigned: {saved.Voice?.Name ?? "None"}\r\n\r\n{saved.Notes}";
        }
        catch (Exception ex) { profile.Text = $"Cannot load voice profile: {ex.Message}"; }
    }

    private void OpenStudio()
    {
        if (Selected.Cue is not VoiceCue cue) return;
        Stop(Bus.Voices);
        using var dialog = new VoiceStudio(cue, voiceProject, account, portraits.For(recruit));
        dialog.ShowDialog(this);
        ShowProfile();
        RefreshSlot();
    }

    private void RefreshSlot()
    {
        var entry = mix[Selected];
        paths = mix.Resolve(Selected).Files;
        add.Text = Selected.Bus switch
        {
            Bus.Effects => "Set WAV/MP3…",
            Bus.Voices => "Add lines…",
            _ => "Add tracks…"
        };
        level.Value = entry.Level;
        percentage.Text = $"{entry.Level}%";
        files.Items.Clear();
        foreach (var path in paths)
            files.Items.Add((File.Exists(path) ? "" : "[Missing] ") + Path.GetFileName(path));
        if (Selected.HasFallback && paths.Count == 0) files.Items.Add("Built-in  /  " + Selected.Name);
        if (files.Items.Count > 0) files.SelectedIndex = 0;
        ShowSource();
    }

    private void ShowSource()
    {
        int index = files.SelectedIndex;
        play.Enabled = index >= 0;
        remove.Enabled = index >= 0 && (Selected.Bus != Bus.Effects || mix[Selected].Files != null);
        source.Text = index >= 0 && index < paths.Count ? paths[index] : Selected.Bus switch
        {
            Bus.Effects when Selected.IsSupplyCall => "Set a WAV or MP3 to enable this call. Captions still appear.",
            Bus.Effects when Slot.MenuMoves.Contains(Selected) => "Set a WAV or MP3 for main-menu moves. Heave and Ho alternate when both are set.",
            Bus.Effects => "Generated by the game",
            Bus.Voices => "No lines yet. Add WAV, MP3 or OGG clips to shuffle for this moment.",
            _ => "No tracks — this scene is silent."
        };
    }

    private void Choose()
    {
        bool effect = Selected.Bus == Bus.Effects;
        using var dialog = new OpenFileDialog
        {
            Filter = effect ? "Sound effects (WAV, MP3)|*.wav;*.mp3" : "Game audio|*.mp3;*.ogg;*.wav",
            Multiselect = !effect
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (effect)
        {
            string wave = EffectImport.Prepare(dialog.FileName, AudioManagerApp.Folder);
            Change(mix[Selected] with { Files = [wave] });
            return;
        }
        if (dialog.FileNames.Any(path => !LocalMix.Supported(Selected.Bus, path)))
            throw new InvalidDataException("Choose MP3, OGG Vorbis or WAV tracks.");
        var chosen = paths.Union(dialog.FileNames, StringComparer.OrdinalIgnoreCase).ToList();
        Change(mix[Selected] with { Files = chosen });
        files.SelectedIndex = paths.FindIndex(path => path.Equals(dialog.FileName, StringComparison.OrdinalIgnoreCase));
    }

    private void Change(Assignment entry)
    {
        Stop(Selected.Bus);
        Save(entry);
        RefreshSlot();
    }

    private void Save(Assignment entry)
    {
        var previous = mix[Selected];
        try { mix.SaveAssignment(AudioManagerApp.MixPath, Selected, entry); }
        catch (Exception ex)
        {
            level.Value = previous.Level;
            MessageBox.Show(this, ex.Message, "Could not save mix");
        }
    }

    private void Play()
    {
        var slot = Selected;
        Stop(slot.Bus);
        foley ??= new Foley(new AudioSources(AppContext.BaseDirectory).Resolve);
        var entry = mix[slot];
        var preview = new Preview(slot) { Level = entry.Level / 100f };
        playing[slot.Bus] = preview;
        preview.Start(paths.ElementAtOrDefault(files.SelectedIndex), entry.Files == null, foley);
        if (!timer.Enabled) elapsed.Restart();
        timer.Start();
        ShowPlaying();
    }

    private void TickAudio()
    {
        float seconds = (float)elapsed.Elapsed.TotalSeconds;
        elapsed.Restart();
        FrameworkDispatcher.Update();
        foreach (var pair in playing.ToArray())
            if (!pair.Value.Update(seconds)) Stop(pair.Key);
    }

    private void Stop(Bus bus)
    {
        if (playing.Remove(bus, out var preview)) preview.Dispose();
        if (playing.Count == 0) timer.Stop();
        ShowPlaying();
    }

    private void ShowPlaying() => status.Text = playing.Count == 0 ? "Preview stopped." :
        "Playing: " + string.Join("    •    ", playing.Values.Select(p => p.Slot.Key));

    private void StopAll()
    {
        foreach (var bus in playing.Keys.ToArray()) Stop(bus);
    }

    private void Export()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Export all unmuted audio and levels to an empty folder. Only export cleared recordings.",
            UseDescriptionForTitle = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        mix.Export(dialog.SelectedPath);
        status.Text = $"Exported to {dialog.SelectedPath}. Review before copying into the game project.";
    }

    private void Launch()
    {
        StopAll();
        mix.Save(AudioManagerApp.MixPath);
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--audition") { UseShellExecute = false })?.Dispose();
        status.Text = "Test game launched. Relaunch to hear further changes.";
    }

    private void Attempt(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            StopAll();
            MessageBox.Show(this, ex.Message, "Audio manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopAll();
            timer.Dispose();
            portraits.Dispose();
            foley?.Dispose();
        }
        base.Dispose(disposing);
    }
}
