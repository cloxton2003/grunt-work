using System.Drawing;
using System.Windows.Forms;
using GruntWork.Core;
using GruntWork.Game;
using GameColor = Microsoft.Xna.Framework.Color;

internal sealed class RecruitPortraits : IDisposable
{
    private readonly Dictionary<Talent, Bitmap> faces = [];
    private Bitmap? atlas;

    public Bitmap For(Recruit recruit)
    {
        if (faces.TryGetValue(recruit.Talent, out var face)) return face;
        atlas ??= new Bitmap(Ink.ArtPath("recruits.png"));
        const int cell = Costumes.FaceSize;
        int index = RecruitArt.For(recruit.Talent).Cell;
        face = new Bitmap(64, 64);
        using (var canvas = Graphics.FromImage(face))
        {
            canvas.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            canvas.DrawImage(atlas, new Rectangle(0, 0, face.Width, face.Height),
                new Rectangle(index % 6 * cell, index / 6 * cell, cell, cell), GraphicsUnit.Pixel);
        }
        var skin = Color.FromArgb((int)Costumes.Swatch(true, recruit.Look.Skin));
        var pigment = new GameColor(skin.R, skin.G, skin.B).ToVector3();
        for (int y = 0; y < face.Height; y++)
        for (int x = 0; x < face.Width; x++)
        {
            var pixel = face.GetPixel(x, y);
            if (pixel.A == 0) continue;
            var dyed = Costumes.DyeFace(new GameColor(pixel.R, pixel.G, pixel.B, pixel.A), pigment,
                x * cell / face.Width, y * cell / face.Height);
            face.SetPixel(x, y, Color.FromArgb(dyed.A, dyed.R, dyed.G, dyed.B));
        }
        faces.Add(recruit.Talent, face);
        return face;
    }

    public void Dispose()
    {
        foreach (var face in faces.Values) face.Dispose();
        atlas?.Dispose();
    }
}

internal sealed class RecruitPicker : Form
{
    public Recruit Selected { get; private set; }

    public RecruitPicker(Recruit current, RecruitPortraits portraits, CastingVoice[] voices)
    {
        Selected = current;
        Text = "Voices  /  Choose a recruit";
        Font = new Font("Segoe UI", 9);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1020, 454);
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = Roster.Columns,
            RowCount = (Roster.All.Length + Roster.Columns - 1) / Roster.Columns,
            AutoScroll = true, Padding = new Padding(8)
        };
        var hint = new Label
        {
            Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(10, 4, 10, 4),
            UseMnemonic = false, AutoEllipsis = true
        };
        Controls.AddRange([grid, hint]);
        for (int i = 0; i < grid.ColumnCount; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / grid.ColumnCount));
        for (int i = 0; i < grid.RowCount; i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / grid.RowCount));
        foreach (var recruit in Roster.All)
        {
            var suggestion = CastingSuggestion.For(recruit, voices);
            var card = new Button
            {
                Dock = DockStyle.Fill, MinimumSize = new Size(84, 115),
                Text = $"{recruit.Name}\n{suggestion.Voice?.Name.Split(' ')[0] ?? suggestion.Style}",
                AccessibleName = $"{recruit.Name}, suggested voice: {suggestion.Label}",
                UseMnemonic = false, AutoEllipsis = true, Image = portraits.For(recruit),
                TextImageRelation = TextImageRelation.ImageAboveText,
                BackColor = recruit == current ? Color.FromArgb(125, 82, 11) : Color.FromArgb(35, 57, 49),
                ForeColor = Color.White, FlatStyle = FlatStyle.Flat
            };
            var bio = VoiceScripts.For(recruit).Notes.Replace("\r\n", "  /  ");
            void ShowDetails() => hint.Text = $"{recruit.Name}    /    Suggested voice: {suggestion.Label}\n{bio}";
            card.MouseEnter += (_, _) => ShowDetails();
            card.Enter += (_, _) => ShowDetails();
            card.Click += (_, _) => { Selected = recruit; DialogResult = DialogResult.OK; };
            grid.Controls.Add(card);
            if (current == recruit) ActiveControl = card;
        }
    }
}
