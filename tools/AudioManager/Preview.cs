using Microsoft.Xna.Framework.Audio;

namespace GruntWork.Game;

// Keep one voice per bus so a cue can be heard against both beds.
internal sealed class Preview(Slot slot) : IDisposable
{
    private MusicTrack? track;
    private SoundEffect? replacement;
    private SoundEffectInstance? effect;
    public Slot Slot => slot;
    public float Level { get; set; }

    public void Start(string? path, bool useDefault, Foley foley)
    {
        if (slot.Bus != Bus.Effects)
        {
            track = new MusicTrack(path ?? throw new InvalidDataException("Select a track."));
            return;
        }
        if ((useDefault && !slot.IsCall) || (path == null && slot.HasFallback))
            effect = foley.Preview(slot);
        else
        {
            replacement = SoundEffect.FromFile(path ?? throw new InvalidDataException("Select a WAV."));
            effect = replacement.CreateInstance();
        }
        effect.Volume = Level;
        effect.Play();
    }

    public bool Update(float seconds)
    {
        if (track != null) return track.Update(seconds, Level, 1);
        if (effect == null) return false;
        effect.Volume = Level;
        return effect.State == SoundState.Playing;
    }

    public void Dispose()
    {
        effect?.Dispose();
        replacement?.Dispose();
        track?.Dispose();
    }
}
