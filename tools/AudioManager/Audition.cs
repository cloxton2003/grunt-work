using GruntWork.Core;
using Microsoft.Xna.Framework.Audio;

namespace GruntWork.Game;

internal sealed partial class Workshop
{
    internal required LocalMix Mix { get; init; }
    private MusicPlayer? ambience;

    partial void PrepareAudition(Foley effects, MusicPlayer soundtrack)
    {
        Window.Title = "Grunt Work — local audio test";
        effects.Configure(Mix);
        voices?.Configure(Mix);
        soundtrack.Configure(Mix, Bus.Music);
        ambience = new();
        ambience.Configure(Mix, Bus.Ambience);
    }

    partial void UpdateAudition(float seconds) => ambience?.Update(session, seconds);
    partial void EndAudition() => ambience?.Dispose();
}

internal sealed partial class VoicePlayer
{
    internal void Configure(LocalMix mix)
    {
        foreach (var cue in VoiceCue.All)
        {
            var entry = mix[Slot.Voice(cue)];
            if (entry.Files != null) libraries[cue] = new MusicLibrary(entry.Files);
            levels[cue] = entry.Level / 100f;
        }
    }
}

internal sealed partial class MusicPlayer
{
    private readonly Dictionary<MusicScene, float> levels = [];

    internal void Configure(LocalMix mix, Bus bus)
    {
        foreach (var scene in Enum.GetValues<MusicScene>())
        {
            var entry = mix[new Slot(bus, scene.ToString())];
            levels[scene] = entry.Level / 100f;
            if (entry.Files != null || bus == Bus.Ambience)
                libraries[scene] = new MusicLibrary(entry.Files ?? []);
        }
    }

    partial void AdjustVolume(MusicScene scene, ref float volume) => volume *= levels[scene];
}

internal sealed partial class Foley
{
    private readonly Dictionary<SoundEffect, float> levels = [];

    internal void Configure(LocalMix mix)
    {
        if (silent) return;
        foreach (var cue in sounds.Keys.ToArray())
            sounds[cue] = Apply(cue.ToString(), sounds[cue]);
        foreach (var item in calls.Keys.ToArray())
            calls[item] = Apply($"Call: {item}", calls[item]);
        if (payday != null) payday = Apply("Reward", payday);

        SoundEffect Apply(string name, SoundEffect original)
        {
            var entry = mix[new Slot(Bus.Effects, name)];
            var effect = original;
            if (entry.Files is [var path])
            {
                try
                {
                    effect = SoundEffect.FromFile(path);
                    original.Dispose();
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    // A moved or unreadable override must not disable the other effects.
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }
            levels[effect] = entry.Level / 100f;
            return effect;
        }
    }

    partial void AdjustGain(SoundEffect effect, ref float gain) => gain *= levels.GetValueOrDefault(effect, 1f);

    internal SoundEffectInstance Preview(string name)
    {
        if (silent) throw new InvalidOperationException("Audio hardware is unavailable.");
        var effect = name switch
        {
            "Reward" => payday,
            _ when name.StartsWith("Call: ") => calls.GetValueOrDefault(Enum.Parse<Item>(name[6..])),
            _ => sounds[Enum.Parse<Sound>(name)]
        };
        return effect?.CreateInstance() ?? throw new InvalidDataException($"Missing effect: {name}");
    }
}
