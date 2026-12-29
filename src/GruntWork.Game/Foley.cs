using GruntWork.Core;
using Microsoft.Xna.Framework.Audio;

namespace GruntWork.Game;

internal sealed partial class Foley : IDisposable
{
    private readonly Dictionary<SoundEffect, float> levels = [];
    private readonly Dictionary<Sound, SoundEffect> sounds = [];
    private readonly Dictionary<Item, SoundEffect> calls = [];
    private readonly Dictionary<Slot, SoundEffect> menuClips = [];
    private readonly MenuChant chant;
    private readonly int[] delay = new int[Enum.GetValues<Sound>().Length];
    private SoundEffect? payday;
    private bool silent;

    public Foley(Func<Slot, AudioSource> resolve)
    {
        try
        {
            payday = Load(Slot.Reward, Chimes);
            foreach (var slot in Slot.MenuMoves)
            {
                if (Load(slot) is { } clip) menuClips.Add(slot, clip);
            }
            foreach (var cue in Enum.GetValues<Sound>())
            {
                if (Load(Slot.Effect(cue), () => BuiltIn(cue)) is { } effect)
                    sounds.Add(cue, effect);
            }
            foreach (var item in Enum.GetValues<Item>())
            {
                if (item == Item.None) continue;
                if (Load(Slot.Call(item)) is { } clip) calls.Add(item, clip);
            }
        }
        catch (Exception ex) when (ex is NoAudioHardwareException or InvalidOperationException or TypeInitializationException)
        { silent = true; }
        chant = new(slot => menuClips.TryGetValue(slot, out var clip) && levels[clip] > 0);

        SoundEffect? Load(Slot slot, Func<SoundEffect>? fallback = null)
        {
            var source = resolve(slot);
            SoundEffect? effect = null;
            if (source.Files is [var path])
            {
                try { effect = SoundEffect.FromFile(path); }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    // One bad override must not silence the rest of the game.
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }
            effect ??= fallback?.Invoke();
            if (effect != null) levels.Add(effect, source.Gain);
            return effect;
        }
    }

    private static SoundEffect BuiltIn(Sound cue) => cue is Sound.WaveStart or Sound.Horn
        ? WarHorn() : StationSounds.Create(cue) ?? Synthesize(cue);

    public void Step()
    {
        for (int i = 0; i < delay.Length; i++) if (delay[i] > 0) delay[i]--;
    }
    public bool Play(Sound cue, Preferences settings, float x = 640)
    {
        if (silent || settings.Quiet || settings.Volume == 0 || delay[(int)cue] > 0) return false;
        delay[(int)cue] = cue == Sound.Break ? 7 : 5;
        if (cue == Sound.WaveStart) return PlayEffect(sounds[cue], settings, 0, 0, .094f);
        float pitch = cue is Sound.Lock or Sound.Horn ? 0 : Random.Shared.NextSingle() * .12f - .06f;
        return PlayEffect(sounds[cue], settings, pitch, Math.Clamp((x - 640) / 1100, -1, 1));
    }

    public bool Shout(SupplyCall call, Preferences settings)
    {
        if (silent || settings.Quiet || settings.Volume == 0 || !calls.TryGetValue(call.Item, out var clip)) return false;
        return PlayEffect(clip, settings, Random.Shared.NextSingle() * .09f - .06f,
            (call.Destination.At.X - 640) / 1500, .094f);
    }

    private bool PlayEffect(SoundEffect effect, Preferences settings, float pitch, float pan, float gain = .065f)
    {
        gain *= levels[effect];
        if (gain == 0) return false;
        try { return effect.Play(settings.Volume * gain, pitch, pan); }
        catch (InstancePlayLimitException) { return false; }
        catch (Exception e) when (e is NoAudioHardwareException or InvalidOperationException)
        { silent = true; return false; }
    }

    private const int rate = 22050;

    public void UpdateMenu(Session session)
    {
        var settings = session.Settings;
        if (chant.Step(session.Page, session.Cursor) is Slot slot && !silent && !settings.Quiet && settings.Volume > 0)
            PlayEffect(menuClips[slot], settings, 0, 0);
    }

    public void Reward(Preferences settings)
    {
        if (!silent && !settings.Quiet && settings.Volume > 0 && payday != null)
            PlayEffect(payday, settings, 0, 0);
    }

    private static SoundEffect Chimes()
    {
        double[] notes = [523.25, 659.25, 784, 1046.5];
        byte[] pcm = new byte[rate * 2];
        for (int i = 0; i < rate; i++)
        {
            double sample = 0;
            for (int n = 0; n < notes.Length; n++)
            {
                double t = (double)i / rate - n * .095;
                if (t < 0 || t >= .7) continue;
                double phase = Math.Tau * notes[n] * t;
                double envelope = Math.Min(1, t * 120) * Math.Exp(-8 * t);
                sample += envelope * (Math.Sin(phase) + .24 * Math.Sin(phase * 2.72));
            }
            BitConverter.TryWriteBytes(pcm.AsSpan(i * 2), (short)(11500 * sample));
        }
        return new(pcm, rate, AudioChannels.Mono);
    }

    private static SoundEffect WarHorn()
    {
        var mix = new double[(int)(rate * 1.75)];
        var random = new Random(47);
        Voice(0, .59, 110);
        Voice(.46, 1.23, 165);
        Voice(.54, 1.16, 109);

        byte[] pcm = new byte[mix.Length * 2];
        for (int i = 0; i < mix.Length; i++)
            BitConverter.TryWriteBytes(pcm.AsSpan(i * 2), (short)(28000 * Math.Tanh(mix[i])));
        return new(pcm, rate, AudioChannels.Mono);

        void Voice(double start, double length, double hz)
        {
            double phase = 0;
            for (int i = 0; i < length * rate; i++)
            {
                double t = (double)i / rate;
                double progress = t / length;
                double breath = 2 * random.NextDouble() - 1;
                double bend = 1 - .13 * Math.Exp(-35 * t) + .008 * Math.Sin(31 * t);
                phase += Math.Tau * hz * bend / rate;
                double tone = .42 * Math.Sin(phase) + .24 * Math.Sin(2 * phase) + .19 * Math.Sin(3 * phase)
                        + .11 * Math.Sin(5 * phase) + .03 * breath;
                double attack = Math.Min(1, t / .09);
                double release = Math.Min(1, (1 - progress) * 3);
                mix[(int)(start * rate) + i] += tone * attack * release;
            }
        }
    }

    private static SoundEffect Synthesize(Sound cue)
    {
        (double hz, double slide, double noise, double duration) = cue switch
        {
            Sound.Craft => (659, 190, .11, .27),
            Sound.Volley => (920, -780, .78, .30),
            Sound.Oil => (84, -45, .82, .72),
            Sound.Hit => (123, -84, .51, .41),
            Sound.Impact => (146, -109, .68, .54),
            Sound.Lock => (518, 260, .02, .2),
            Sound.Boss => (96, -39, .15, 1.1),

            _ => (179, -120, .74, .27)
        };

        var random = new Random((int)cue);
        byte[] pcm = new byte[2 * (int)(rate * duration)];
        double phase = 0;
        for (int i = 0; i < pcm.Length / 2; i++)
        {
            double t = i / (rate * duration);
            phase += Math.Tau * (hz + slide * (cue == Sound.Lock ? (t > .4 ? 1 : 0) : t)) / rate;
            double sound = (1 - noise) * (.65 * Math.Sin(phase) + .22 * Math.Sin(2.01 * phase) + .13 * Math.Sin(3 * phase))
                + noise * (2 * random.NextDouble() - 1);
            double envelope = Math.Min(1, t * 45) * Math.Pow(1 - t, duration > .8 ? .72 : 2);
            BitConverter.TryWriteBytes(pcm.AsSpan(i * 2), (short)(sound * envelope * 30000));
        }
        return new(pcm, rate, AudioChannels.Mono);
    }
    public void Dispose()
    {
        payday?.Dispose();
        foreach (var clip in menuClips.Values) clip.Dispose();
        foreach (var effect in sounds.Values) effect.Dispose();
        foreach (var clip in calls.Values) clip.Dispose();
    }
}
