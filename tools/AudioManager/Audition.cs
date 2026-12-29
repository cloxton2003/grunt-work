using GruntWork.Core;
using Microsoft.Xna.Framework.Audio;

namespace GruntWork.Game;

internal sealed partial class Foley
{
    internal SoundEffectInstance Preview(Slot slot)
    {
        if (silent) throw new InvalidOperationException("Audio hardware is unavailable.");
        string name = slot.Name;
        var effect = name switch
        {
            _ when Slot.MenuMoves.Contains(slot) => menuClips.GetValueOrDefault(slot),
            "Reward" => payday,
            _ when name.StartsWith("Call: ") => calls.GetValueOrDefault(Enum.Parse<Item>(name[6..])),
            _ => sounds[Enum.Parse<Sound>(name)]
        };
        return effect?.CreateInstance() ?? throw new InvalidDataException($"Missing effect: {name}");
    }
}
