using System.Net;
using System.Net.NetworkInformation;
using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace GruntWork.Game;

internal sealed class PhoneHost : IAsyncDisposable
{
    private readonly WebApplication app;
    public PhoneInputs Inputs { get; } = new();
    public string Address => app.Urls.Single();

    public static IPAddress LanAddress()
    {
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces()
            .OrderByDescending(a => a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211))
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)) continue;
            var properties = adapter.GetIPProperties();
            if (properties.GatewayAddresses.Count == 0) continue;
            foreach (var entry in properties.UnicastAddresses)
                if (entry.Address.GetAddressBytes() is [10, _, _, _] or [192, 168, _, _] or [172, >= 16 and <= 31, _, _])
                    return entry.Address;
        }
        throw new InvalidOperationException("No private LAN address");
    }

    public PhoneHost(IPAddress address)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.Listen(address, 0);
            server.Limits.MaxConcurrentConnections = 32;
            server.Limits.MaxConcurrentUpgradedConnections = 24;
            server.Limits.MaxRequestBodySize = 0;
        });
        app = builder.Build();
        app.UseWebSockets();
        app.Run(Handle);
    }

    public Task StartAsync() => app.StartAsync();

    private async Task Handle(HttpContext context)
    {
        var request = context.Request;
        context.Response.StatusCode = 403;
        if (request.Method != "GET" || "http://" + request.Host.Value != Address) return;
        if (request.Path == "/")
        {
            context.Response.StatusCode = 200;
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers.XFrameOptions = "DENY";
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.SendFileAsync(Path.Combine(AppContext.BaseDirectory, "phone.html"));
            return;
        }
        if (request.Path != "/pad" || !context.WebSockets.IsWebSocketRequest ||
            request.Headers.Origin.ToString() != Address) return;

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
        var buffer = new byte[64];
        PhoneInputs.Connection? phone = null;
        try
        {
            timeout.CancelAfter(5000);
            var hello = await socket.ReceiveAsync(buffer.AsMemory(), timeout.Token);
            if (!hello.EndOfMessage || hello.MessageType != WebSocketMessageType.Text || hello.Count != 32) return;
            phone = Inputs.Connect(Encoding.ASCII.GetString(buffer, 0, hello.Count), Environment.TickCount64);
            if (phone == null)
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "Scan again", timeout.Token);
                return;
            }
            await Send(phone.Token);
            while (socket.State == WebSocketState.Open)
            {
                timeout.CancelAfter(4000);
                var packet = await socket.ReceiveAsync(buffer.AsMemory(), timeout.Token);
                if (packet.MessageType == WebSocketMessageType.Close)
                {
                    // The controller closes deliberately before the OS freezes a hidden tab.
                    Inputs.Disconnect(phone, sleeping: (int?)socket.CloseStatus == 4001);
                    phone = null;
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
                    break;
                }
                if (!packet.EndOfMessage || packet.MessageType != WebSocketMessageType.Binary || packet.Count != 3) break;
                var status = Inputs.Receive(phone, (sbyte)buffer[0], (sbyte)buffer[1], buffer[2], Environment.TickCount64);
                if (status == null) break;
                await Send(status);
            }
        }
        catch (Exception error) when (error is OperationCanceledException or WebSocketException) { }
        finally
        {
            if (phone != null) Inputs.Disconnect(phone);
        }

        Task Send(string text) => socket.SendAsync(new ArraySegment<byte>(Encoding.ASCII.GetBytes(text)),
            WebSocketMessageType.Text, true, timeout.Token);
    }

    public async ValueTask DisposeAsync()
    {
        await app.StopAsync();
        await app.DisposeAsync();
    }
}
