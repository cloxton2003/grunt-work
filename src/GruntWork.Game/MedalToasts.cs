using GruntWork.Core;

namespace GruntWork.Game;

internal sealed class MedalToasts
{
    private readonly Queue<Achievement> pending = new();
    public const float Duration = 3;
    public float Age { get; private set; }
    public Achievement? Current => pending.TryPeek(out var entry) ? entry : null;

    public void Enqueue(Cheat earned)
    {
        foreach (var entry in Achievements.All)
            if (earned.HasFlag(entry.Reward)) pending.Enqueue(entry);
    }

    public void Advance(float seconds)
    {
        if (pending.Count == 0) return;
        Age += seconds;
        if (Age < Duration) return;
        pending.Dequeue();
        Age = 0;
    }
}
