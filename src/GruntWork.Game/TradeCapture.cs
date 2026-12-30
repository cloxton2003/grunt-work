using System.Numerics;
using GruntWork.Core;
using Microsoft.Xna.Framework.Graphics;

namespace GruntWork.Game;

internal sealed partial class Workshop
{
    // Deterministic UI fixtures. Use the real input, XP and hand flow; stage stock instead of playing 25 waves.
    private void CaptureTrades(Ink canvas, RenderTarget2D target, SpriteBatch renderer)
    {
        foreach (int count in new[] { 1, 2, 3, 6 })
        {
            var game = new Session(new() { ReducedMotion = true }, seed: 19);
            var view = new Picture(canvas, game);
            var idle = Enumerable.Range(0, count).Select(i => new Reading($"Pad{i}", $"Pad{i}", default)).ToArray();
            void Tap(Func<int, Reading> input)
            {
                game.Tick(Enumerable.Range(0, count).Select(input).ToArray());
                game.Tick(idle);
            }
            void Save(string name)
            {
                GraphicsDevice.SetRenderTarget(target);
                canvas.Begin();
                view.Draw(idle, null);
                canvas.End();
                GraphicsDevice.SetRenderTarget(null);
                SaveFrame(target, renderer, $"Trade-{game.Team.Members.Count}-{name}", 1080);
            }
            for (int i = 0; i < 3; i++) Tap(p => idle[p] with { A = true });
            if (count == 6)
            {
                // Exercise every badge and hint at the narrowest card width, then wrap back to Grunt.
                game.Settings.Best = 20;
                for (int start = 0; start < Roster.All.Length; start += count)
                {
                    for (int i = 0; i < count; i++)
                        Tap(p => idle[p] with { Stick = start > 0 || i < p ? Vector2.UnitX : default });
                    Save($"Group-{start / count + 1}");
                }
                for (int i = 0; i < count; i++)
                    Tap(p => idle[p] with { Stick = i < count - p ? Vector2.UnitX : default });
                game.Settings.Best = 0;
            }
            if (count == 1) Save("Starter");
            if (count is 2 or 3)
            {
                for (int i = 0; i < 3; i++)
                    Tap(p => idle[p] with { Stick = i <= p ? Vector2.UnitX : default });
                Save("Roster");
                Tap(p => idle[p] with { A = p == 0, Info = p == 2 });
                Save("Mixed");
                // Reopen P1 and close P3's info before readying the whole group.
                Tap(p => idle[p] with { B = p is 0 or 2 });
            }
            else
            {
                Tap(p => idle[p] with { Stick = p % 2 == 0 ? Vector2.UnitY : default });
                for (int i = 0; i < 6; i++)
                    Tap(p => idle[p] with { Stick = i < (p == 0 ? 5 : p) ? Vector2.UnitX : default });
                Tap(p => idle[p] with { A = p == 1 });
                Save("Locked");
                if (count > 1) Tap(p => idle[p] with { B = p == 1 });
                game.Settings.Best = 20;
                Save("Roster");
                Tap(p => idle[p] with { Info = p == 0 });
                Save("Info");
            }
            Tap(p => idle[p] with { A = true });
            Save("Ready");
            Tap(p => idle[p] with { A = true });
            var yard = game.World ?? throw new InvalidOperationException("Capture crew not ready");
            if (yard.Crew.Count != count) throw new InvalidOperationException("Capture lost a seat");
            void Clear(int surplus)
            {
                for (int tick = 0; tick < 4000 && yard.Clock < Siege.Duration - 1; tick++)
                {
                    yard.Enemies.Clear();
                    game.Tick(idle);
                }
                foreach (var machine in yard.Machines) Array.Clear(machine.Stock);
                Array.Clear(yard.Reserve);
                yard.Reserve[(int)Item.Log] = surplus + 1;
                yard.Enemies.Clear();
                game.Tick(idle);
                for (int tick = 0; tick <= WaveTally.Duration; tick++) game.Tick(idle);
            }
            Clear(12 * count);
            Save("Cards");
            Tap(p => idle[p] with { Info = p == 0 });
            Save("Detail");
            if (count is 2 or 3)
            {
                Tap(p => idle[p] with { A = p == 1, Stick = p == 0 ? Vector2.UnitY : default });
                for (int tick = 0; tick < Session.ChoiceDuration - 4 * 60; tick++) game.Tick(idle);
                Save("Countdown");
                continue;
            }
            for (int i = 0; i < 4; i++) Tap(p => idle[p] with { A = true });
            while (yard.Wave < 5) yard.Next();
            Clear(3 * count);
            Save("Mastery");
            Tap(p => idle[p] with { Info = p == 0 });
            Save("Mastery-Info");
            Tap(p => idle[p] with { A = true });
            while (yard.Wave < 20) yard.Next();
            Clear(57 * count);
            for (int i = 0; i < 18; i++) Tap(p => idle[p] with { A = true });
            Save("Overtime");
            Tap(p => idle[p] with { Start = p == 0 });
            Tap(p => idle[p] with { Info = p == 0 });
            Save("Build");
            Tap(p => idle[p] with { B = p == 0 });
            Tap(p => idle[p] with { Start = p == 0 });
            Tap(p => idle[p] with { A = true });
            while (yard.Wave < 25) yard.Next();
            Clear(0);
            if (!game.Voting) throw new InvalidOperationException("Expected fortress vote");
            if (count > 1)
            {
                Tap(p => idle[p] with { Stick = p % 2 == 0 ? Vector2.UnitX : default });
                Tap(p => idle[p] with { A = p is 1 or 2 or 4 });
            }
            Save("Vote");
        }
    }
}
