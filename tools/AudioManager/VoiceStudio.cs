using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using GruntWork.Core;
using GruntWork.Game;

internal sealed class VoiceStudio : Form
{
    private sealed record Scope(string Name, VoiceMoment? Moment = null, string? Line = null, bool WholeCast = false)
    {
        public override string ToString() => Name;
    }

    private readonly Recruit recruit;
    private readonly VoiceProject project;
    private readonly ElevenLabsAccount account;
    private readonly Panel editor = new();
    private readonly TextBox notes = Editor("Personality and casting notes");
    private readonly Dictionary<VoiceMoment, TextBox> scripts = [];
    private readonly ComboBox voices = Picker("ElevenLabs voice");
    private readonly ComboBox models = Picker("Speech model");
    private readonly ComboBox scope = Picker("Generation scope");
    private readonly Button reviewButton = new();
    private readonly Button example = new();
    private readonly LinkLabel suggestion = new() { AutoEllipsis = true, UseMnemonic = false };
    private readonly ExamplePlayer player = new();
    private readonly Label status = new() { AutoEllipsis = true, UseMnemonic = false };
    private readonly Button close = new() { Text = "Close" };
    private CancellationTokenSource? operation;
    private bool recording;
    private bool dirty;

    public VoiceStudio(VoiceCue cue, VoiceProject project, ElevenLabsAccount account, Image portrait)
    {
        recruit = cue.Character;
        this.project = project;
        this.account = account;
        var profile = project.Load(recruit);
        Text = $"Grunt Work  /  ElevenLabs  /  {recruit.Name}";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(870, 636);
        MinimumSize = Size;
        StartPosition = FormStartPosition.CenterParent;

        var right = AnchorStyles.Top | AnchorStyles.Right;
        var wide = right | AnchorStyles.Left;
        var bottom = AnchorStyles.Bottom | AnchorStyles.Left;
        var end = AnchorStyles.Bottom | AnchorStyles.Right;
        editor.Bounds = new Rectangle(0, 0, 870, 572);
        editor.Anchor = wide | AnchorStyles.Bottom;
        Controls.Add(editor);
        Place(new PictureBox { Image = portrait, SizeMode = PictureBoxSizeMode.Zoom }, 14, 8, 64, 64, AnchorStyles.Top | AnchorStyles.Left);
        Place(new Label { Text = $"{recruit.Name}    /    {recruit.Benefit}    /    {recruit.Quirk}", Font = new Font(Font, FontStyle.Bold) }, 85, 17, 485, 28, wide);
        Place(new Button { Text = "API key…" }, 575, 10, 116, 36, right).Click += async (_, _) => await Run(EditKey);
        Place(new Button { Text = "Load voices" }, 699, 10, 153, 36, right).Click += async (_, _) => await Run(LoadVoices);
        Place(new Label { Text = "Personality and casting notes  /  Not sent to ElevenLabs" }, 85, 53, 760, 24, wide);
        Place(notes, 18, 78, 834, 64, wide);
        Place(new Label { Text = "ElevenLabs voice  /  Name and ID" }, 18, 151, 530, 24, wide);
        Place(voices, 18, 176, 554, 30, wide);
        Place(new Label { Text = "Model" }, 585, 151, 265, 24, right);
        Place(models, 585, 176, 267, 30, right);
        Place(suggestion, 18, 219, 545, 28, wide).LinkClicked += (_, _) =>
        {
            if (suggestion.Tag is CastingVoice voice) voices.SelectedItem = voice;
        };
        Place(example, 585, 210, 267, 37, right).Click += async (_, _) => await PlayExample();
        Place(new Label { Text = "Script  /  Click a line to review it individually, or choose a batch below. One spoken line per row." }, 18, 258, 834, 26, wide);

        var grid = Place(new TableLayoutPanel { ColumnCount = 2, RowCount = 2 }, 14, 284, 842, 222, wide | AnchorStyles.Bottom);
        for (int i = 0; i < 2; i++)
        {
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        }
        foreach (var moment in VoiceCue.For(recruit))
        {
            string title = Slot.Voice(moment).Name;
            var box = new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new Padding(7) };
            var script = Editor(title);
            script.Dock = DockStyle.Fill;
            script.Text = profile.Scripts[moment.Moment];
            string? CurrentLine()
            {
                int row = script.GetLineFromCharIndex(script.SelectionStart);
                return script.Lines.ElementAtOrDefault(row)?.Trim();
            }
            script.TextChanged += (_, _) => { dirty = true; PopulateScopes(moment.Moment, CurrentLine()); };
            script.MouseUp += (_, _) => SelectLine(moment.Moment, CurrentLine());
            script.KeyUp += (_, _) => SelectLine(moment.Moment, CurrentLine());
            script.WordWrap = false;
            script.ScrollBars = ScrollBars.Both;
            scripts.Add(moment.Moment, script);
            box.Controls.Add(script);
            grid.Controls.Add(box);
        }
        scope.DropDownWidth = 680;
        scope.SelectedIndexChanged += (_, _) => reviewButton.Text =
            scope.SelectedItem is Scope { Line: not null } ? "Review one line…" : "Review batch…";
        PopulateScopes(cue.Moment);
        Place(scope, 18, 527, 296, 32, bottom | AnchorStyles.Right);
        Place(reviewButton, 324, 521, 166, 38, end).Click += async (_, _) => await Run(Review);
        Place(new Button { Text = "Open takes folder" }, 500, 521, 180, 38, end).Click += (_, _) => OpenFolder();
        Place(new Button { Text = "Save profile" }, 690, 521, 162, 38, end).Click += (_, _) => SaveProfile();
        status.Bounds = new Rectangle(18, 582, 690, 48);
        status.Anchor = bottom | AnchorStyles.Right;
        close.Bounds = new Rectangle(722, 578, 130, 38);
        close.Anchor = end;
        Controls.AddRange([status, close]);
        close.Click += (_, _) => Close();
        CancelButton = close;
        notes.Text = profile.Notes;
        models.Items.AddRange(VoiceProfile.Models);
        models.SelectedItem = profile.Model;
        PopulateVoices(profile.Voice);
        notes.TextChanged += (_, _) => dirty = true;
        voices.SelectedIndexChanged += (_, _) => { dirty = true; StopExample(); };
        models.SelectedIndexChanged += (_, _) => dirty = true;
        status.Text = !account.HasKey ? "Start with API key. You can edit and save profiles offline." :
            account.Voices.Length == 0 ? "Key saved. Load voices to choose from your ElevenLabs account." :
            "Preview an existing example for free. Only Generate requests new speech.";
    }

    private void PopulateScopes(VoiceMoment moment, string? line = null)
    {
        scope.BeginUpdate();
        scope.Items.Clear();
        foreach (var cue in VoiceCue.For(recruit))
        {
            foreach (var text in VoiceProject.Lines(scripts[cue.Moment].Text))
                scope.Items.Add(new Scope($"{cue.Moment}: {text}", cue.Moment, text));
        }
        foreach (var cue in VoiceCue.For(recruit))
            scope.Items.Add(new Scope($"Batch: {Slot.Voice(cue)}", cue.Moment));
        scope.Items.Add(new Scope($"Batch: {recruit.Name} / All moments"));
        scope.Items.Add(new Scope("Batch: All recruits with assigned voices", WholeCast: true));
        SelectLine(moment, line);
        scope.EndUpdate();
    }

    private void SelectLine(VoiceMoment moment, string? line)
    {
        var choices = scope.Items.Cast<Scope>().Where(item => item.Moment == moment);
        scope.SelectedItem = choices.FirstOrDefault(item => item.Line != null && item.Line == line) ?? choices.First();
    }

    private static TextBox Editor(string name) => new()
    {
        AccessibleName = name, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical
    };

    private static ComboBox Picker(string name) => new() { AccessibleName = name, DropDownStyle = ComboBoxStyle.DropDownList };

    private T Place<T>(T control, int x, int y, int width, int height, AnchorStyles anchor) where T : Control
    {
        control.SetBounds(x, y, width, height);
        control.Anchor = anchor;
        editor.Controls.Add(control);
        return control;
    }

    private void PopulateVoices(CastingVoice? saved)
    {
        bool wasDirty = dirty;
        voices.Items.Clear();
        voices.Items.Add("No voice assigned");
        voices.Items.AddRange(account.Voices);
        if (saved != null && account.Voices.All(v => v.Id != saved.Id))
            voices.Items.Add(new CastingVoice(saved.Id, saved.Name));
        voices.SelectedItem = voices.Items.OfType<CastingVoice>().FirstOrDefault(v => v.Id == saved?.Id);
        if (voices.SelectedIndex < 0) voices.SelectedIndex = 0;
        var match = CastingSuggestion.For(recruit, account.Voices);
        suggestion.Text = $"Suggested voice: {match.Label}";
        suggestion.Tag = match.Voice;
        suggestion.LinkArea = new LinkArea(0, match.Voice == null ? 0 : suggestion.Text.Length);
        StopExample();
        dirty = wasDirty;
    }

    private void StopExample()
    {
        if (player.Playing) status.Text = "Example stopped.";
        player.Stop();
        example.Enabled = voices.SelectedItem is CastingVoice { Example: not null };
        example.Text = example.Enabled ? "Preview example (free)" : "No example available";
    }

    private async Task PlayExample()
    {
        if (player.Playing) { StopExample(); return; }
        if (voices.SelectedItem is not CastingVoice voice) return;
        example.Text = "Stop example";
        status.Text = $"Previewing {voice.Name}’s existing example. No synthesis credits used.";
        try
        {
            if (!await player.Play(voice)) return;
            status.Text = "Example finished.";
        }
        catch (Exception)
        {
            status.Text = "Cannot play this example. Reload voices or check your connection and audio device. No speech generated.";
        }
        StopExample();
    }

    private async Task EditKey(CancellationToken cancellation)
    {
        if (!account.EditKey(this)) return;
        PopulateVoices(voices.SelectedItem as CastingVoice);
        if (account.HasKey) await LoadVoices(cancellation);
        else status.Text = "Key removed. Profiles and takes are unchanged.";
    }

    private async Task LoadVoices(CancellationToken cancellation)
    {
        status.Text = "Loading ElevenLabs voices…";
        await account.LoadVoices(cancellation);
        var saved = voices.SelectedItem as CastingVoice;
        PopulateVoices(saved);
        status.Text = saved != null && !account.Voices.Any(v => v.Id == saved.Id)
            ? "Saved voice missing from this account. Choose another before generating."
            : $"Loaded {account.Voices.Length} voices. Select a voice and save this recruit's profile.";
    }

    private bool SaveProfile()
    {
        try
        {
            var profile = new VoiceProfile(notes.Text, voices.SelectedItem as CastingVoice, models.Text,
                scripts.ToDictionary(pair => pair.Key, pair => pair.Value.Text));
            project.Save(recruit, profile);
            dirty = false;
            status.Text = $"Saved {recruit.Name}'s profile locally.";
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not save profile");
            return false;
        }
    }

    private async Task Review(CancellationToken cancellation)
    {
        if (scope.SelectedItem is not Scope selection || !SaveProfile()) return;
        if (!selection.WholeCast && voices.SelectedItem is not CastingVoice)
            throw new InvalidOperationException("Load voices and choose a voice for this recruit first.");
        var plan = project.Plan(selection.WholeCast ? Roster.All : [recruit], selection.Moment, selection.Line);
        if (plan.Count == 0)
        {
            status.Text = "Nothing to add. Check voice assignments and script rows, or play existing takes in Voices.";
            return;
        }

        using var review = new TakeReview(plan);
        if (review.ShowDialog(this) != DialogResult.OK) return;
        var selected = review.Selected;
        var api = selected.Any(take => !take.Cached) ? account.Connect() : null;
        recording = true;
        int completed = 0;
        foreach (var take in selected)
        {
            if (cancellation.IsCancellationRequested) break;
            status.Text = $"{completed + 1} / {selected.Count}    {take.Cue.Character.Name}    {take.Cue.Moment}    {take.Text}";
            await project.Record(take, api, cancellation);
            completed++;
        }
        status.Text = $"Added {completed} of {selected.Count} takes. Close to play them in Voices.";
    }

    private async Task Run(Func<CancellationToken, Task> action)
    {
        if (operation != null) return;
        StopExample();
        using var source = new CancellationTokenSource();
        operation = source;
        editor.Enabled = false;
        close.Text = "Stop";
        try { await action(source.Token); }
        catch (OperationCanceledException) when (source.IsCancellationRequested && !recording)
        {
            status.Text = "Cancelled.";
        }
        catch (Exception ex)
        {
            string message = ex is OperationCanceledException ? "ElevenLabs timed out." : ex.Message;
            if (recording) message += "\n\nCompleted takes are saved. Check ElevenLabs history before retrying a failed request.";
            MessageBox.Show(this, message, "ElevenLabs", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            status.Text = recording ? "Batch stopped. Review again to resume." : "Check your API key and connection.";
        }
        finally
        {
            operation = null;
            recording = false;
            editor.Enabled = true;
            close.Enabled = true;
            close.Text = "Close";
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopExample();
        if (operation != null)
        {
            e.Cancel = true;
            operation.Cancel();
            close.Enabled = false;
            status.Text = recording ? "Stopping after this take…" : "Cancelling…";
        }
        else if (dirty)
        {
            var answer = MessageBox.Show(this, $"Save changes to {recruit.Name}'s profile?", "Voice profile",
                MessageBoxButtons.YesNoCancel);
            e.Cancel = answer == DialogResult.Cancel || answer == DialogResult.Yes && !SaveProfile();
        }
        base.OnFormClosing(e);
    }

    private void OpenFolder()
    {
        try
        {
            string folder = Path.Combine(project.Generated, "Voices", recruit.Name);
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Could not open takes"); }
    }
}
