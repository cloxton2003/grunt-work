using GruntWork.Core;
using System.Numerics;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private readonly List<(Effect effect, int age, int variation)> effects = [];
    private readonly Random cosmetic = new(23);
    public int Shake { get; private set; }
    private SupplyCall call;
    private string? callCaption;
    private string? waveCaption;
    private int captionTicks;
    public void ResetEffects() { effects.Clear(); Shake = captionTicks = 0; }
    public void ShowWarning(string? caption) => waveCaption = caption;
    public void ShowCall(SupplyCall shortage, string? caption)
    {
        call = shortage;
        callCaption = caption;
        captionTicks = 2 * Siege.TickRate;
    }
    private void DrawCall()
    {
        if (captionTicks <= 0) return;
        int x = (int)call.Destination.At.X;
        bool tower = call.Destination.Job == Job.Tower;
        int y = tower ? 34 : (int)call.Destination.At.Y - 102;
        string line = callCaption ?? call.Item switch
        {
            Item.Arrows => "QUIVERS EMPTY!",
            Item.Log => "NEED MORE WOOD!",
            Item.Iron => "WHERE'S THE IRON?",
            Item.Ore => "MORE ORE!",
            Item.Tar => "FETCH THE TAR!",
            Item.Kit => "PATCH THE GATE!",
            _ => "BRING THE OIL!"
        };
        // The towers sit in the gaps between the XP bar and the two corner panels.
        // Break a second phrase at the spoken pause instead of squeezing both into one line.
        int split = line.IndexOf("! ", StringComparison.Ordinal);
        string first = split < 0 ? line : line[..(split + 1)];
        string second = split < 0 ? "" : line[(split + 2)..];
        int textWidth = Math.Max(d.TextWidth(first, 2), d.TextWidth(second, 2));
        int width = Math.Clamp(textWidth + 46, 168, tower ? 188 : 264);
        int height = split < 0 ? 34 : 48;
        if (call.Destination.Job == Job.Catapult)
        {
            // Keep both the throwing arm and the underslung ammo counter visible.
            x += call.Destination.Inward * (width / 2 + 87);
            y = (int)call.Destination.At.Y + 12;
        }
        x = Math.Clamp(x, width / 2 + 4, 1276 - width / 2);
        d.Panel(x - width / 2, y - height / 2, width, height, Gold);
        Goods(call.Item, x - width / 2 + 21, y, 10);
        d.Text(first, x + 12, y - (split < 0 ? 7 : 15), 2, Cream, max: width - 46);
        if (split >= 0) d.Text(second, x + 12, y + 1, 2, Cream, max: width - 46);
    }
    public void Animate(Siege world)
    {
        if (captionTicks > 0) captionTicks--;
        Shake = Math.Max(0, Shake - 1);
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var (fx, age, v) = effects[i];
            if (age > (fx.Target.X == 1 ? 65 : 26)) effects.RemoveAt(i);
            else effects[i] = (fx, age + 1, v);
        }
        foreach (var fx in world.Events)
        {
            var effect = world.Road == null ? ProjectEffect(world.Map, fx) : fx;
            if (fx.Sound is not (Sound.Chop or Sound.Mine) && fx.OperatorSeat is int seat &&
                world.Crew.Find(w => w.Seat.Number == seat) is Worker worker)
            {
                int x = DisplayX(world, worker);
                int face = x < fx.Position.X ? 1 : -1;
                float reach = fx.Sound == Sound.Bind ? 21 : 46;
                if (worker.Character.Talent == Talent.Cute) reach *= .8f;
                effect = fx with { Position = new(x + face * reach, worker.Position.Y - 15) };
            }
            if (fx.Sound is Sound.Splash or Sound.Quench)
            {
                // Tower interactions happen at ground level, but the fire is upstairs.
                var tower = world.Towers.FirstOrDefault(t => t.Building.Position == fx.Position);
                Vector2 fire = fx.Position + new Vector2(32, -28);
                if (tower != null)
                {
                    var perch = Perch(world.Map, tower.Side);
                    fire = new(perch.X + 32, perch.Y - 20);
                }
                effect = effect with { Position = effect.Position - new Vector2(0, 20), Target = fire };
            }
            effects.Add((effect, 0, cosmetic.Next(100)));
            if (fx.Sound is Sound.Launch or Sound.Crush || fx.Target.X == 1) Shake = 11;
            else if (fx.Sound is Sound.Hit or Sound.Impact) Shake = Math.Max(Shake, 6);
        }
    }
    private static Effect ProjectEffect(Keep map, Effect fx)
    {
        if (fx.Sound is Sound.Hit or Sound.Break or Sound.Oil or Sound.Crush or Sound.Shatter or Sound.Stomp)
            return fx with { Position = Battlefield(map, fx.Position) };
        if (fx.Sound != Sound.Volley) return fx;

        var impact = Battlefield(map, fx.Target + new Vector2(0, 22)) - new Vector2(0, 22);
        int side = fx.Position.X < 640 ? -1 : 1;
        var perch = Perch(map, side);
        return fx with { Position = new(perch.X - side * 24, perch.Y - 31), Target = impact };
    }

    private void DrawEffects()
    {
        foreach (var (fx, age, v) in effects)
        {
            int x = (int)fx.Position.X, y = (int)fx.Position.Y;
            bool boss = fx.Target.X == 1;
            if (fx.Sound == Sound.Volley && age < Siege.ArrowFlight)
            {
                float t = age / (float)Siege.ArrowFlight;
                var p = Vector2.Lerp(fx.Position, fx.Target, t);
                p.Y -= 4 * t * (1 - t) * (23 + v % 45);
                int dx = (int)(fx.Target.X - fx.Position.X) / 9;
                int dy = (int)(fx.Target.Y - fx.Position.Y) / 9 + (int)(32 * t - 16);
                d.Line((int)p.X - dx, (int)p.Y - dy, (int)p.X, (int)p.Y, 4, Gold);
                d.Oval((int)p.X, (int)p.Y, 4, 4, Cream);
                continue;
            }
            if (fx.Sound == Sound.Volley) { x = (int)fx.Target.X; y = (int)fx.Target.Y; }
            if (fx.Sound is Sound.Horn or Sound.WaveStart or Sound.Drum or Sound.Whistle || game.Settings.ReducedMotion) continue;
            if (fx.Sound is Sound.Stomp or Sound.Launch)
            {
                d.Opacity = .48f * Math.Max(0, 1 - age / 24f);
                for (int i = -2; i <= 2; i++)
                    d.Oval(x + i * (age + 4), y - age / 2 + i * i, 5 + age / 3, 4 + age / 4, 0xe7c28b);
                d.Opacity = 1;
                continue;
            }
            if (fx.Sound is Sound.Splash or Sound.Quench)
            {
                WaterSplash(fx, age);
                continue;
            }
            if (fx.Sound == Sound.GatePatch)
            {
                GatePlank(age);
                continue;
            }
            bool debris = fx.Sound is Sound.Shatter or Sound.Crush;
            for (int i = 0; i < (boss ? 22 : debris ? 12 : 6); i++)
            {
                int u = x + (int)(Math.Sin(i * 5 + v) * age * (boss ? 3 : 1.2f));
                int j = y + (int)(age * (age * .11 - (boss ? 6 : 3) - Math.Cos(i + v) * 1.5));
                if (boss) d.Rod(u, j, u + (int)(17 * Math.Sin(age * .2 + i)), j - 10, 11, i % 2 == 0 ? Muted : 0x9f5330);
                else if (debris)
                    d.Rod(u, j, u + (int)(8 * Math.Sin(age * .4 + i)), j - 5, 4, i % 2 == 0 ? Muted : 0x76bdda);
                else if (fx.Sound is Sound.Chop or Sound.Hammer or Sound.Bind)
                    d.Line(u, j, u + (int)(7 * Math.Sin(i + age * .42)), j - 4, 3, i % 2 == 0 ? 0xab5e2eu : 0xffd088u);
                else d.Oval(u, j, Math.Max(1, 6 - age / 5), 3, fx.Sound switch
                {
                    Sound.Scoop => 0x662567,
                    Sound.Stir => 0xff9421,
                    Sound.Mine => 0x73dcff,
                    Sound.Hit or Sound.Impact or Sound.Oil => Red,
                    Sound.Pickup or Sound.Craft => Teal,
                    _ => Gold
                });
            }
        }
    }
}
