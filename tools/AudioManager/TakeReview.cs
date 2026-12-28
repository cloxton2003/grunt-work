using System.Drawing;
using System.Windows.Forms;
using GruntWork.Game;

internal sealed class TakeReview : Form
{
    private readonly CheckedListBox lines = new()
    {
        CheckOnClick = true, HorizontalScrollbar = true, IntegralHeight = false, AccessibleName = "Takes to generate or reuse"
    };
    private readonly Label totals = new();
    private readonly Button generate = new() { DialogResult = DialogResult.OK };
    private readonly List<Take> plan;

    public TakeReview(List<Take> plan)
    {
        this.plan = plan;
        Text = "ElevenLabs  /  Review takes";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(850, 490);
        MinimumSize = Size;
        StartPosition = FormStartPosition.CenterParent;
        var bottom = AnchorStyles.Bottom | AnchorStyles.Left;
        var end = AnchorStyles.Bottom | AnchorStyles.Right;
        var top = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        var all = new Button { Text = "Select all", Bounds = new Rectangle(16, 432, 110, 38), Anchor = bottom };
        var none = new Button { Text = "Clear", Bounds = new Rectangle(134, 432, 98, 38), Anchor = bottom };
        var cancel = new Button { Text = "Cancel", Bounds = new Rectangle(724, 432, 110, 38), Anchor = end, DialogResult = DialogResult.Cancel };
        lines.Bounds = new Rectangle(16, 54, 818, 316);
        lines.Anchor = top | AnchorStyles.Bottom;
        totals.Bounds = new Rectangle(16, 382, 818, 46);
        totals.Anchor = bottom | AnchorStyles.Right;
        generate.Bounds = new Rectangle(525, 432, 190, 38);
        generate.Anchor = end;
        Controls.AddRange([new Label
        {
            Text = "New lines use ElevenLabs credits. Reuse adds an existing MP3 back to the mix. Old takes stay in the playlist.",
            Bounds = new Rectangle(16, 14, 818, 40), Anchor = top
        }, lines, totals, all, none, generate, cancel]);
        CancelButton = cancel;
        foreach (var take in plan)
            lines.Items.Add($"{(take.Cached ? "Reuse" : "New")}   /   {take.Cue.Character.Name}   /   {Slot.Voice(take.Cue)}   /   {take.Text}   —   {take.Voice.Name} ({take.Model})   /   {take.Voice.Id}", true);
        lines.ItemCheck += (_, e) => UpdateTotals(e);
        all.Click += (_, _) => CheckAll(true);
        none.Click += (_, _) => CheckAll(false);
        UpdateTotals();
    }

    public List<Take> Selected => lines.CheckedIndices.Cast<int>().Select(index => plan[index]).ToList();

    private void CheckAll(bool value)
    {
        for (int i = 0; i < plan.Count; i++) lines.SetItemChecked(i, value);
    }

    private void UpdateTotals(ItemCheckEventArgs? change = null)
    {
        // ItemCheck fires before CheckedIndices includes the new state.
        int paid = 0, characters = 0, reused = 0;
        for (int i = 0; i < plan.Count; i++)
        {
            bool selected = change?.Index == i ? change.NewValue == CheckState.Checked : lines.GetItemChecked(i);
            if (!selected) continue;
            if (plan[i].Cached) reused++;
            else
            {
                paid++;
                characters += plan[i].Text.Length;
            }
        }
        totals.Text = $"{paid} new requests   /   {characters:N0} text characters   /   {reused} reused.   Actual credit cost depends on voice and model.";
        generate.Enabled = paid + reused > 0;
        generate.Text = paid == 0 ? "Reuse takes" : $"Generate {paid} new";
    }
}
