using GruntWork.Core;
using Microsoft.Xna.Framework.Input;
using Vector2 = System.Numerics.Vector2;

namespace GruntWork.Game;

internal sealed class Hardware
{
    public List<Reading> Devices { get; } = [];
    private readonly Dictionary<int, (string Id, string Label, string? Model)> pads = [];
    private int generation;
    private bool toggleHeld;
    public PhonePanel Phones { get; } = new();
    public bool Poll(Session session, bool capture)
    {
        Devices.Clear();
        bool pair = false;
        for (int i = 0; i < GamePad.MaximumGamePadCount; i++)
        {
            var pad = GamePad.GetState(i, GamePadDeadZone.None);
            if (!pad.IsConnected)
            {
                pads.Remove(i);
                continue;
            }
            var caps = GamePad.GetCapabilities(i);
            pair |= pad.IsButtonDown(Buttons.RightShoulder);
            string label = $"P{i} {caps.DisplayName}";
            if (!pads.TryGetValue(i, out var info) || info.Label != label || info.Model != caps.Identifier)
                pads[i] = info = ($"P{i}-{caps.Identifier}-{++generation}", label, caps.Identifier);
            var stick = pad.ThumbSticks.Left;
            var move = new Vector2(stick.X, -stick.Y);
            int Axis(Buttons pos, Buttons neg) => (pad.IsButtonDown(pos) ? 1 : 0) - (pad.IsButtonDown(neg) ? 1 : 0);
            var arrow = new Vector2(Axis(Buttons.DPadRight, Buttons.DPadLeft), Axis(Buttons.DPadDown, Buttons.DPadUp));
            Devices.Add(new(info.Id, info.Label, arrow == Vector2.Zero ? move : arrow,
                pad.IsButtonDown(Buttons.A), pad.IsButtonDown(Buttons.B), pad.IsButtonDown(Buttons.Start),
                pad.IsButtonDown(Buttons.Y), pad.IsButtonDown(Buttons.X), pad.IsButtonDown(Buttons.LeftShoulder)));
        }
        var keys = Keyboard.GetState();
        bool toggle = keys.IsKeyDown(Keys.Enter) && (keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt));
        void Layout(string id, Keys left, Keys right, Keys up, Keys down, Keys a, Keys b, Keys start, Keys customize, Keys setup, Keys info)
        {
            int Held(Keys k) => keys.IsKeyDown(k) ? 1 : 0;
            Devices.Add(new(id, id, new(Held(right) - Held(left), Held(down) - Held(up)),
                !(a == Keys.Enter && (toggle || toggleHeld)) && (keys.IsKeyDown(a) || id == "WASD" && (keys.IsKeyDown(Keys.Space) || keys.IsKeyDown(Keys.E))),
                keys.IsKeyDown(b) || id == "WASD" && keys.IsKeyDown(Keys.Q),
                keys.IsKeyDown(start) || id == "WASD" && keys.IsKeyDown(Keys.LeftShift),
                keys.IsKeyDown(customize), keys.IsKeyDown(setup), keys.IsKeyDown(info)));
        }
        Layout("WASD", Keys.A, Keys.D, Keys.W, Keys.S, Keys.F, Keys.G, Keys.T, Keys.C, Keys.R, Keys.V);
        Layout("IJKL", Keys.J, Keys.L, Keys.I, Keys.K, Keys.U, Keys.O, Keys.P, Keys.M, Keys.N, Keys.H);
        Layout("ARROWS", Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Enter, Keys.RightShift, Keys.Back, Keys.Delete, Keys.End, Keys.Insert);
        if (!capture) Phones.Poll(pair || keys.IsKeyDown(Keys.F2), session, Devices);
        if (keys.IsKeyDown(Keys.Escape))
        {
            int index = Devices.FindIndex(r => r.Id == (session.Team.Captain?.Device ?? "WASD"));
            if (index >= 0)
            {
                var reading = Devices[index];
                Devices[index] = session.Page is Page.Yard or Page.Cards or Page.Check
                    ? reading with { Start = true } : reading with { B = true };
            }
        }
        bool changed = toggle && !toggleHeld;
        toggleHeld = toggle || toggleHeld && keys.IsKeyDown(Keys.Enter);
        return changed;
    }
}
