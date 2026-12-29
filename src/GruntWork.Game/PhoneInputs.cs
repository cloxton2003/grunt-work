using System.Numerics;
using System.Security.Cryptography;
using GruntWork.Core;

namespace GruntWork.Game;

// The socket owns a connection, not a seat. Replacing a connection invalidates its old callbacks.
internal sealed class PhoneInputs
{
    private const int DisconnectAfter = 3_000;
    private const int SleepGrace = 5 * 60_000;

    internal sealed class Connection(string token, int number)
    {
        public string Token { get; } = token;
        public int Number { get; } = number;
        public string Id => Latest.Id;
        public long Seen;
        public bool Closed;
        public bool Sleeping;
        public int DeviceLifetime => Sleeping ? SleepGrace : DisconnectAfter;
        public int TokenLifetime => Sleeping ? SleepGrace + 30_000 : 30_000;
        public bool Release = true;
        public Reading Latest = new($"Phone {number}", $"Phone {number}", default);
        public readonly Queue<Reading> Changes = new();
        public string Status = "Waiting";
    }

    private readonly Lock gate = new();
    private readonly Dictionary<string, Connection> phones = [];
    private string invitation = "";
    private long expires;
    private int serial;
    private static string Secret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    public string Invite(long now)
    {
        lock (gate)
        {
            expires = now + 120_000;
            return invitation = Secret();
        }
    }

    public Connection? Connect(string key, long now)
    {
        lock (gate)
        {
            if (phones.TryGetValue(key, out var old) && now - old.Seen < old.TokenLifetime)
            {
                var replacement = new Connection(key, old.Number) { Seen = now };
                phones[key] = replacement;
                return replacement;
            }
            if (now >= expires || key.Length != 32 || key != invitation || phones.Count >= 12) return null;
            var phone = new Connection(Secret(), ++serial) { Seen = now };
            phones.Add(phone.Token, phone);
            return phone;
        }
    }

    public void Disconnect(Connection phone, bool sleeping = false)
    {
        lock (gate)
        {
            phone.Closed = true;
            phone.Sleeping = sleeping;
            Reset(phone);
        }
    }

    public string? Receive(Connection phone, sbyte x, sbyte y, byte buttons, long now)
    {
        lock (gate)
        {
            if (phones.GetValueOrDefault(phone.Token) != phone || phone.Closed ||
                x is < -100 or > 100 || y is < -100 or > 100 || buttons > 63) return null;
            if (now - phone.Seen >= DisconnectAfter) return null;
            if (now - phone.Seen >= 250) Reset(phone);
            phone.Seen = now;
            var next = new Reading(phone.Id, phone.Id, new Vector2(x, y) / 100,
                (buttons & 1) != 0, (buttons & 2) != 0, (buttons & 4) != 0,
                (buttons & 8) != 0, (buttons & 16) != 0, (buttons & 32) != 0);
            // Coalesce analog updates but keep both edges and the aim at each press.
            if (next != (phone.Latest with { Stick = next.Stick }))
            {
                if (phone.Changes.Count >= 12) return null;
                phone.Changes.Enqueue(next);
            }
            phone.Latest = next;
            return phone.Status;
        }
    }

    private static void Reset(Connection phone)
    {
        phone.Changes.Clear();
        phone.Latest = new(phone.Id, phone.Id, default);
        phone.Release = true;
    }

    public void Append(List<Reading> devices, Session game, long now)
    {
        lock (gate)
        {
            foreach (var phone in phones.Values)
            {
                long age = now - phone.Seen;
                var seat = game.Team.Find(phone.Id);
                if (seat == null && age < phone.DeviceLifetime) phone.Sleeping = false;
                if (age >= phone.TokenLifetime) phones.Remove(phone.Token);
                if (age >= phone.DeviceLifetime) continue;
                if (age >= 250 || phone.Closed) Reset(phone);
                bool full = game.Team.Members.Count == 6 && game.Page != Page.Recovery;
                phone.Status = $"{game.Page}:{seat?.Number + 1 ?? (full ? -1 : 0)}";
                if (seat != null && game.CanDropOut) phone.Status += ":drop";
                if (phone.Release) devices.Add(new(phone.Id, phone.Id, default));
                else devices.Add(phone.Changes.TryDequeue(out var change) ? change : phone.Latest);
                phone.Release = false;
            }
        }
    }
}
