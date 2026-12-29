using System.Net;
using System.Net.WebSockets;
using System.Numerics;
using System.Text;
using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class PhoneTests
{
    [Fact]
    public void RefreshClearsHeldButtonsAndCannotTakeAReassignedSeat()
    {
        var inputs = new PhoneInputs();
        var game = new Session(new(), true);
        var original = Assert.IsType<PhoneInputs.Connection>(inputs.Connect(inputs.Invite(0), 0));
        void Tick(long now)
        {
            List<Reading> devices = [new("pad", "Pad", default, now == 3100)];
            inputs.Append(devices, game, now);
            game.Tick(devices);
        }
        Tick(0);
        inputs.Receive(original, 100, 0, 1, 1);
        Tick(2);
        var seat = Assert.Single(game.Team.Members);
        inputs.Disconnect(original);
        var refreshed = Assert.IsType<PhoneInputs.Connection>(inputs.Connect(original.Token, 100));
        Assert.Null(inputs.Receive(original, 100, 0, 1, 101));
        Tick(101);
        Assert.Same(seat, Assert.Single(game.Team.Members));
        Assert.Equal(default, game.For(seat));
        Assert.Null(inputs.Receive(refreshed, 101, 0, 0, 102));
        Assert.Null(inputs.Receive(refreshed, 0, 0, 64, 102));
        Tick(3100);
        Assert.Equal("pad", Assert.Single(game.Team.Members).Device);
        Assert.NotNull(inputs.Connect(original.Token, 3101));
        Tick(3102);
        Assert.Null(game.Team.Find(original.Id));
        Assert.Equal("pad", Assert.Single(game.Team.Members).Device);
    }

    [Fact]
    public void QuickTapsHaveReleaseFramesAndStaleInputGoesNeutral()
    {
        var inputs = new PhoneInputs();
        var game = new Session(new(), true);
        string invite = inputs.Invite(0);
        var phone = Assert.IsType<PhoneInputs.Connection>(inputs.Connect(invite, 0));
        Assert.Null(inputs.Connect(invite, 120_000));
        List<Reading> devices = [];
        void Tick(long now)
        {
            devices.Clear();
            inputs.Append(devices, game, now);
            game.Tick(devices);
        }
        Tick(0);
        Assert.Empty(game.Team.Members);
        foreach (byte mask in new byte[] { 1, 0, 1, 0 }) inputs.Receive(phone, 0, 100, mask, 1);
        foreach (bool down in new[] { true, false, true, false })
        {
            Tick(2);
            Assert.Equal(down, game.Input.Frame[phone.Id].A);
            Assert.Equal(Vector2.UnitY, game.Input.Frame[phone.Id].Move);
        }
        Assert.Single(game.Team.Members);
        inputs.Receive(phone, 0, 0, 32, 3);
        Tick(4);
        Assert.True(game.Input.Frame[phone.Id].Info);
        inputs.Receive(phone, 100, 0, 1, 10);
        Tick(260);
        Assert.Equal(default, game.Input.Frame[phone.Id]);
        Tick(3010);
        Assert.Empty(game.Team.Members);
        Assert.Empty(devices);
    }

    [Fact]
    public async Task ScreenLockKeepsSeatNeutralUntilTheSameTabResumes()
    {
        await using var host = new PhoneHost(IPAddress.Loopback);
        await host.StartAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var cancel = timeout.Token;
        var endpoint = new Uri(host.Address.Replace("http:", "ws:") + "/pad");
        var game = new Session(new(), diagnostic: true);
        var inputs = host.Inputs;
        void Tick(long elapsed = 0)
        {
            List<Reading> devices = [];
            inputs.Append(devices, game, Environment.TickCount64 + elapsed);
            game.Tick(devices);
        }

        using var phone = new ClientWebSocket();
        phone.Options.SetRequestHeader("Origin", host.Address);
        await phone.ConnectAsync(endpoint, cancel);
        var invite = Encoding.ASCII.GetBytes(inputs.Invite(Environment.TickCount64));
        await phone.SendAsync(invite.AsMemory(), WebSocketMessageType.Text, true, cancel);
        byte[] buffer = new byte[64];
        var hello = await phone.ReceiveAsync(buffer.AsMemory(), cancel);
        string token = Encoding.ASCII.GetString(buffer, 0, hello.Count);
        Tick();
        await phone.SendAsync(new byte[] { 100, 0, 1 }.AsMemory(), WebSocketMessageType.Binary, true, cancel);
        await phone.ReceiveAsync(buffer.AsMemory(), cancel);
        Tick();
        Tick();
        var seat = Assert.Single(game.Team.Members);
        Assert.Equal(Vector2.UnitX, game.For(seat).Move);
        var position = seat.Position;
        await phone.CloseOutputAsync((WebSocketCloseStatus)4001, "Sleeping", cancel);
        await phone.ReceiveAsync(buffer.AsMemory(), cancel);
        Tick(65_000);
        Assert.Same(seat, Assert.Single(game.Team.Members));
        Assert.Equal(position, seat.Position);
        Assert.Equal(default, game.For(seat));
        var resumed = Assert.IsType<PhoneInputs.Connection>(inputs.Connect(token, Environment.TickCount64 + 65_000));
        Tick(65_001);
        Assert.Same(seat, game.Team.Find(resumed.Id));
        Assert.Equal(default, game.For(seat));
        inputs.Receive(resumed, -100, 0, 0, Environment.TickCount64 + 65_002);
        Tick(65_003);
        Assert.True(seat.Position.X < position.X);
        inputs.Disconnect(resumed, sleeping: true);
        Tick(365_004);
        Assert.Empty(game.Team.Members);
    }

    [Fact]
    public async Task MixedQuickSiegeOverWebSockets()
    {
        await using var host = new PhoneHost(IPAddress.Loopback);
        await host.StartAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cancel = timeout.Token;
        using var http = new HttpClient();
        Assert.Contains("A · Join", await http.GetStringAsync(host.Address, cancel));
        http.DefaultRequestHeaders.Host = "wrong.local";
        Assert.Equal(HttpStatusCode.Forbidden, (await http.GetAsync(host.Address, cancel)).StatusCode);
        var endpoint = new Uri(host.Address.Replace("http:", "ws:") + "/pad");
        using var foreign = new ClientWebSocket();
        foreign.Options.SetRequestHeader("Origin", "http://wrong.local");
        await Assert.ThrowsAsync<WebSocketException>(() => foreign.ConnectAsync(endpoint, cancel));

        async Task<string> Exchange(ClientWebSocket socket, byte[] data, WebSocketMessageType type)
        {
            await socket.SendAsync(data.AsMemory(), type, true, cancel);
            byte[] reply = new byte[64];
            var result = await socket.ReceiveAsync(reply.AsMemory(), cancel);
            return Encoding.ASCII.GetString(reply, 0, result.Count);
        }
        async Task<string> Pair(ClientWebSocket socket, string key)
        {
            socket.Options.SetRequestHeader("Origin", host.Address);
            await socket.ConnectAsync(endpoint, cancel);
            return await Exchange(socket, Encoding.ASCII.GetBytes(key), WebSocketMessageType.Text);
        }
        Task<string> Send(ClientWebSocket socket, byte mask = 0, sbyte x = 0) =>
            Exchange(socket, [unchecked((byte)x), 0, mask], WebSocketMessageType.Binary);

        var game = new Session(new());
        var inputs = host.Inputs;
        string invitation = inputs.Invite(Environment.TickCount64);
        using var first = new ClientWebSocket();
        using var second = new ClientWebSocket();
        using var third = new ClientWebSocket();
        string token = await Pair(first, invitation);
        Assert.NotEqual(token, await Pair(second, invitation));
        await Pair(third, invitation);
        void Tick(bool confirm = false, long delay = 0)
        {
            List<Reading> devices = [new("P0", "Pad", default, confirm), new("P1", "Pad", default, confirm)];
            inputs.Append(devices, game, Environment.TickCount64 + delay);
            game.Tick(devices);
        }
        Tick(true);
        Tick();
        Assert.Empty(game.Team.Members);
        async Task ConfirmAll(ClientWebSocket phone)
        {
            foreach (var socket in new[] { phone, second, third })
            {
                await Send(socket, 1);
                await Send(socket);
            }
            Tick(true);
            Tick();
        }
        await ConfirmAll(first);
        Assert.Equal(5, game.Team.Members.Count);
        Assert.Equal("Tavern:3", await Send(first));
        using var refreshed = new ClientWebSocket();
        Assert.Equal(token, await Pair(refreshed, token));
        Tick();
        Assert.Equal(5, game.Team.Members.Count);
        Tick(true);
        Tick();
        await ConfirmAll(refreshed);
        Assert.True(game.AllReady);
        Tick(true);
        Tick();
        var world = Assert.IsType<Siege>(game.World);
        var sender = world.Crew[2];
        var target = world.Crew[0];
        sender.Position = new(430, 424);
        target.Position = new(330, 424);
        sender.Cargo = target.Cargo = Item.Arrows;
        sender.Count = 2;
        target.Count = 1;
        Assert.Equal("Yard:3", await Send(refreshed, 1, -100));
        Tick();
        Tick();
        Assert.True(sender.Position.X < 430);
        Assert.Equal(1, sender.Count);
        Assert.Equal(2, target.Count);
        await Send(refreshed);
        Tick();
        world.Reserve[(int)Item.Log] = world.ExperienceRequired + 1;
        for (int i = 0; i < 6000 && game.Page == Page.Yard; i++)
        {
            foreach (var tower in world.Towers) if (tower.Ammo == 0) tower.Load(24, 0);
            Tick();
        }
        Assert.Equal(Page.Cards, game.Page);
        Tick();
        await Send(refreshed, 4);
        await Send(refreshed);
        Tick();
        Tick();
        Assert.Equal("Pause:3:drop", await Send(refreshed, 16));
        await Send(refreshed);
        Tick();
        Tick();
        Assert.Same(sender.Seat, game.Leaving);
        Assert.Equal("Pause:3", await Send(refreshed, 2));
        await Send(refreshed);
        Tick();
        Tick();
        Tick(true);
        Tick();
        Assert.Equal(Page.Cards, game.Page);
        await ConfirmAll(refreshed);
        Assert.All(world.Crew, worker => Assert.Equal(1, worker.Picks));
        Tick(delay: 3100);
        Assert.Equal(Page.Recovery, game.Page);
        Assert.Equal(3, game.Missing.Length);
        using var returning = new ClientWebSocket();
        Assert.Equal(token, await Pair(returning, token));
        Tick();
        Assert.Equal(3, game.Missing.Length);
        await Send(returning, 1);
        Tick();
        Assert.Equal(2, game.Missing.Length);
    }
}
