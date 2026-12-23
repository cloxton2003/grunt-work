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
    private int captionTicks;
    public void ResetEffects() { effects.Clear(); Shake = captionTicks = 0; }
    public void ShowCall(SupplyCall shortage)
    {
        call = shortage;
        captionTicks = 2 * Siege.TickRate;
    }
    private void DrawCall()
    {
        if (captionTicks <= 0) return;
        int x = (int)call.Destination.At.X;
        int y = call.Destination.Job == Job.Tower ? 34 : (int)call.Destination.At.Y - 102;
        string line = call.Item switch
        {
            Item.Arrows => "QUIVERS EMPTY!",
            Item.Log => "NEED MORE WOOD!",
            Item.Iron => "WHERE'S THE IRON?",
            Item.Ore => "MORE ORE!",
            Item.Tar => "FETCH THE TAR!",
            Item.Kit => "PATCH THE GATE!",
            _ => "BRING THE OIL!"
        };
        d.Panel(x - 84, y - 17, 168, 34, Gold);
        Goods(call.Item, x - 63, y, 10);
        d.Text(line, x + 12, y - 7, 2, Cream, max: 122);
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
            var effect = world.Road == null ? ProjectEffect(fx) : fx;
            if (fx.Sound is Sound.Chop or Sound.Mine)
                effect = fx with { Position = fx.Position + WorkTargetOffset(fx.Position.X) * YardScale };
            else if (fx.OperatorSeat is int seat && world.Crew.Find(w => w.Seat.Number == seat) is Worker worker)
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
                Vector2 fire = tower == null ? fx.Position + new Vector2(32, -28)
                    : new(640 + tower.Side * 290 + 32, 138);
                effect = effect with { Position = effect.Position - new Vector2(0, 20), Target = fire };
            }
            effects.Add((effect, 0, cosmetic.Next(100)));
            if (fx.Sound is Sound.Hit or Sound.Impact || fx.Target.X == 1) Shake = 6;
        }
    }
    // Keep the approach lanes between the illustrated towers. The simulation
    // and its hit timing stay in the original courtyard coordinates.
    private static Vector2 Battlefield(Vector2 feet) =>
        new(640 + (feet.X - 640) * .67f, feet.Y - Math.Max(0, feet.Y - 105) * .48f);

    private static Effect ProjectEffect(Effect fx)
    {
        if (fx.Sound is Sound.Hit or Sound.Break or Sound.Oil)
            return fx with { Position = Battlefield(fx.Position) };
        if (fx.Sound != Sound.Volley) return fx;

        var impact = Battlefield(fx.Target + new Vector2(0, 22)) - new Vector2(0, 22);
        return fx with { Position = new(fx.Position.X, 127), Target = impact };
    }

    private void DrawEffects()
    {
        foreach (var (fx, age, v) in effects)
        {
            int x = (int)fx.Position.X, y = (int)fx.Position.Y;
            bool boss = fx.Target.X == 1;
            if (fx.Sound == Sound.Volley && age < 14)
            {
                float t = age / 14f;
                var p = Vector2.Lerp(fx.Position, fx.Target, t);
                p.Y -= 4 * t * (1 - t) * (23 + v % 45);
                int dx = (int)(fx.Target.X - fx.Position.X) / 9;
                int dy = (int)(fx.Target.Y - fx.Position.Y) / 9 + (int)(32 * t - 16);
                d.Line((int)p.X - dx, (int)p.Y - dy, (int)p.X, (int)p.Y, 4, Gold);
                d.Oval((int)p.X, (int)p.Y, 4, 4, Cream);
                continue;
            }
            if (fx.Sound == Sound.Volley) { x = (int)fx.Target.X; y = (int)fx.Target.Y; }
            if (fx.Sound is Sound.Horn or Sound.WaveStart or Sound.Drum || game.Settings.ReducedMotion) continue;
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
            for (int i = 0; i < (boss ? 22 : 6); i++)
            {
                int u = x + (int)(Math.Sin(i * 5 + v) * age * (boss ? 3 : 1.2f));
                int j = y + (int)(age * (age * .11 - (boss ? 6 : 3) - Math.Cos(i + v) * 1.5));
                if (boss) d.Rod(u, j, u + (int)(17 * Math.Sin(age * .2 + i)), j - 10, 11, i % 2 == 0 ? Muted : 0x9f5330);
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
