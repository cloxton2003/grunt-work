using GruntWork.Core;
using QRCoder;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed class PhonePanel : IDisposable
{
    private PhoneHost? host;
    private QRCodeData? code;
    private long renew;
    private bool open, held;

    public void Poll(bool pressed, Session game, List<Reading> devices)
    {
        long now = Environment.TickCount64;
        if (game.Page == Page.Tavern) open = true;
        else if (game.Page != Page.Check) open = false;
        else if (pressed && !held) open = !open;
        held = pressed;
        if (open && now >= renew)
        {
            renew = now + 110_000;
            try
            {
                if (host == null)
                {
                    host = new(PhoneHost.LanAddress());
                    host.StartAsync().GetAwaiter().GetResult();
                }
                string url = host.Address + "/#" + host.Inputs.Invite(now);
                code?.Dispose();
                code = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.M);
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine(error);
                Dispose();
                renew = now + 5_000;
            }
        }
        if (!open) renew = 0;
        host?.Inputs.Append(devices, game, now);
    }

    public void Draw(Ink ink, Page page)
    {
        if (page == Page.Tavern)
        {
            if (!open) return;
            DrawCode(Picture.TavernPhoneCenter, 259, 250);
            if (host != null) ink.Label(host.Address.ToUpperInvariant(), Picture.TavernPhoneCenter, 386, 2, Teal, 310);
            return;
        }
        if (!open || page != Page.Check) return;
        ink.Panel(370, 70, 540, 590, Gold, 0x102823);
        ink.Label("JOIN WITH PHONE", 640, 96, 5, Gold);
        DrawCode(640, 350, 400);
        ink.Label("SAME WI-FI   /   SCAN THEN TAP JOIN", 640, 565, 3, Cream, 500);
        if (host != null) ink.Label(host.Address.ToUpperInvariant(), 640, 540, 2, Teal);
        ink.Label("ALLOW GAME ON PRIVATE NETWORKS IN FIREWALL", 640, 600, 2, Gold, 510);
        ink.Label("RB OR F2   /   CLOSE", 640, 628, 3, Teal);

        void DrawCode(int center, int middle, int width)
        {
            if (code == null)
            {
                ink.Label("PHONE HOST UNAVAILABLE", center, middle - 20, 2, Red, width);
                ink.Label("CHECK WI-FI AND RETRY", center, middle + 12, 2, Cream, width);
                return;
            }
            var rows = code.ModuleMatrix;
            int size = width / rows.Count;
            int edge = rows.Count * size;
            int left = center - edge / 2, top = middle - edge / 2;
            ink.Box(left, top, edge, edge, 0xffffff);
            for (int y = 0; y < rows.Count; y++)
                for (int x = 0; x < rows.Count; x++)
                    if (rows[y][x]) ink.Box(left + x * size, top + y * size, size, size, 0);
        }
    }

    public void Dispose()
    {
        code?.Dispose();
        code = null;
        host?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        host = null;
    }
}
