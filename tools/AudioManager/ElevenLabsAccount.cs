using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using GruntWork.Game;

internal sealed class ElevenLabsAccount(string folder)
{
    // Never forward the custom authentication header to a redirect target.
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false });
    private readonly string keyPath = Path.Combine(folder, "elevenlabs.key");
    public CastingVoice[] Voices { get; private set; } = [];
    public bool HasKey => File.Exists(keyPath);

    public ElevenLabs Connect()
    {
        if (!HasKey) throw new InvalidOperationException("Choose API key to set up ElevenLabs first.");
        byte[] plaintext = ProtectedData.Unprotect(File.ReadAllBytes(keyPath), null, DataProtectionScope.CurrentUser);
        try { return new ElevenLabs(Http, Encoding.UTF8.GetString(plaintext)); }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    public async Task LoadVoices(CancellationToken cancellation) =>
        Voices = await Connect().ListVoices(cancellation);

    public bool EditKey(Form owner)
    {
        using var dialog = new Form
        {
            Text = "ElevenLabs  /  Private API key", Font = owner.Font,
            ClientSize = new Size(490, 166), FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false,
            AutoScaleMode = AutoScaleMode.Dpi
        };
        var input = new TextBox
        {
            AccessibleName = "Private API key", UseSystemPasswordChar = true,
            PlaceholderText = HasKey ? "Paste a replacement key" : "Paste your ElevenLabs API key",
            Bounds = new Rectangle(16, 68, 458, 30)
        };
        var save = new Button { Text = "Save key", Bounds = new Rectangle(248, 114, 110, 36), Enabled = false, DialogResult = DialogResult.OK };
        var forget = new Button { Text = "Forget key", Bounds = new Rectangle(16, 114, 120, 36), Enabled = HasKey, DialogResult = DialogResult.No };
        var cancel = new Button { Text = "Cancel", Bounds = new Rectangle(364, 114, 110, 36), DialogResult = DialogResult.Cancel };
        input.TextChanged += (_, _) => save.Enabled = !string.IsNullOrWhiteSpace(input.Text);
        dialog.Controls.AddRange([new Label
        {
            Text = "Allow Voices: Read and Text to Speech. The key is encrypted for your Windows account and never added to the game.",
            Bounds = new Rectangle(16, 12, 458, 52)
        }, input, forget, save, cancel]);
        dialog.AcceptButton = save;
        dialog.CancelButton = cancel;
        switch (dialog.ShowDialog(owner))
        {
            case DialogResult.OK:
                SaveKey(input.Text.Trim());
                break;
            case DialogResult.No:
                File.Delete(keyPath);
                break;
            default:
                return false;
        }
        Voices = [];
        return true;
    }

    private void SaveKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Any(c => c < '!' || c > '~'))
            throw new InvalidDataException("Invalid API key format.");
        Directory.CreateDirectory(folder);
        byte[] plaintext = Encoding.UTF8.GetBytes(key);
        try
        {
            var encrypted = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(keyPath + ".tmp", encrypted);
            File.Move(keyPath + ".tmp", keyPath, true);
        }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }
}
