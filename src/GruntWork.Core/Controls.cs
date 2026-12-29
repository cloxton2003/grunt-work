using System.Numerics;

namespace GruntWork.Core;

public readonly record struct Reading(string Id, string Name, Vector2 Stick, bool A = false, bool B = false, bool Start = false,
    bool Customize = false, bool Setup = false, bool Info = false);
public readonly record struct Command(Vector2 Move, int X, int Y, bool A, bool B, bool Start,
    bool Customize = false, bool Setup = false, bool Info = false)
{
    public int Direction => X != 0 ? X : Y;
    public bool Active => A || B || Start || Direction != 0;
}

public sealed class Controls
{
    private sealed class State
    {
        public Reading Last;
        public int X, Y, Repeat;
        public bool Guard;
    }

    private readonly Dictionary<string, State> devices = [];
    public Dictionary<string, Command> Frame { get; } = [];
    public void Guard()
    {
        foreach (var state in devices.Values) state.Guard = true;
    }

    public static Vector2 Radial(Vector2 raw, float deadZone)
    {
        float length = raw.Length();
        if (length <= deadZone) return Vector2.Zero;
        return raw / length * Math.Min(1, (length - deadZone) / (1 - deadZone));
    }

    public void Sample(IReadOnlyList<Reading> readings, float deadZone)
    {
        Frame.Clear();
        foreach (var raw in readings)
        {
            if (!devices.TryGetValue(raw.Id, out var state)) devices.Add(raw.Id, state = new());
            var move = Radial(raw.Stick, deadZone);
            int x = Math.Abs(move.X) > .52f ? Math.Sign(move.X) : 0;
            int y = x == 0 && Math.Abs(move.Y) > .52f ? Math.Sign(move.Y) : 0;
            if (state.Guard && !raw.A && !raw.B && !raw.Start && !raw.Customize && !raw.Setup && !raw.Info && move.LengthSquared() < .09f) state.Guard = false;
            bool changed = (x, y) != (state.X, state.Y);
            bool pulse = changed || --state.Repeat <= 0;
            if (pulse) state.Repeat = changed ? 23 : 8;
            Frame[raw.Id] = state.Guard ? default : new(move, pulse ? x : 0, pulse ? y : 0,
                raw.A && !state.Last.A, raw.B && !state.Last.B, raw.Start && !state.Last.Start,
                raw.Customize && !state.Last.Customize, raw.Setup && !state.Last.Setup, raw.Info && !state.Last.Info);
            state.Last = raw;
            state.X = x;
            state.Y = y;
        }
        if (devices.Count != Frame.Count)
            foreach (string id in devices.Keys.Except(Frame.Keys).ToArray()) devices.Remove(id);
    }
}

public enum LobbyPanel { Browse, Colours, Setup }

public sealed class Seat(int number, string device)
{
    public int Number { get; } = number;
    public string? Device { get; internal set; } = device;
    public int Profile = -1;
    public Outfit Look = Outfit.Default(number);
    public bool Inspecting { get; internal set; }
    public bool Ready { get; internal set; }
    public LobbyPanel Panel { get; internal set; }
    public int Row { get; internal set; }
    public Outfit Draft { get; internal set; }
    public int DraftProfile { get; internal set; }
    public int RecruitIndex { get; internal set; }
    public Recruit Character => Roster.All[RecruitIndex];
    public Outfit BaseLook => RecruitIndex == 0 ? Outfit.Default(Number) : Character.Look;
    public Vector2 Position = new(390 + number * 100, 500);
}

public sealed class Party
{
    private readonly List<Seat> members = [];
    public IReadOnlyList<Seat> Members => members;
    public Seat? Captain { get; private set; }
    public Seat? Find(string id) => members.Find(s => s.Device == id);
    public Seat? Join(string id)
    {
        if (members.Count == 6 || Find(id) != null) return null;
        int index = Enumerable.Range(0, 6).First(i => members.All(s => s.Number != i));
        var seat = new Seat(index, id);
        members.Add(seat);
        Captain ??= seat;
        return seat;
    }

    public void Pass()
    {
        if (Captain == null) return;
        do Captain = members[(members.IndexOf(Captain) + 1) % members.Count];
        while (Captain.Device == null && members.Exists(s => s.Device != null));
    }

    public void Drop(Seat seat)
    {
        members.Remove(seat);
        if (seat == Captain) Captain = members.Find(s => s.Device != null) ?? members.FirstOrDefault();
    }

    public bool Disconnect(Controls controls)
    {
        bool lost = false;
        foreach (var seat in members)
            if (seat.Device != null && !controls.Frame.ContainsKey(seat.Device))
            {
                seat.Device = null;
                lost = true;
            }
        return lost;
    }

    public bool Reclaim(string id, Seat seat)
    {
        if (seat.Device != null || !members.Contains(seat) || Find(id) != null) return false;
        seat.Device = id;
        return true;
    }
}
