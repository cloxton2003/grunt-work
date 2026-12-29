using GruntWork.Core;

namespace GruntWork.Game;

internal interface IMedalStore
{
    bool TryRead(string id, out bool unlocked);
    bool Unlock(string id);
    bool Store();
}

// Both sides are additive. A Steam unlock restores the cheat, never a wave record or score.
internal sealed class MedalSync(IMedalStore store)
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(2);
    private TimeSpan nextAttempt;
    private Cheat? synced;
    private bool needsStore;
    private bool awaitingResult;
    public bool Synced => synced.HasValue;

    // Use the persistent save identifier, independent of wording, localization and order.
    public static string ApiName(Achievement entry) => $"GW_MEDAL_{(int)entry.Reward}";

    public void Update(Session session, TimeSpan now)
    {
        var settings = session.Settings;
        if (session.Preview || now < nextAttempt || synced == settings.Medals) return;
        bool complete = true;
        foreach (var entry in Achievements.All)
        {
            string id = ApiName(entry);
            if (!store.TryRead(id, out bool unlocked))
            {
                complete = false;
                continue;
            }
            bool earned = Achievements.IsEarned(settings, entry);
            if (unlocked && !earned)
            {
                settings.Medals |= entry.Reward;
                session.Dirty = true;
            }
            if (earned && !unlocked)
            {
                if (store.Unlock(id)) needsStore = true;
                else complete = false;
            }
        }

        // SetAchievement changes Steam's local cache even when the subsequent store fails.
        if (needsStore)
        {
            awaitingResult = store.Store();
            nextAttempt = now + RetryDelay;
            synced = null;
            return;
        }
        synced = complete ? settings.Medals : null;
        nextAttempt = complete ? TimeSpan.Zero : now + RetryDelay;
    }

    public void Stored(bool success)
    {
        if (!awaitingResult) return;
        awaitingResult = false;
        if (!success) return;
        needsStore = false;
        nextAttempt = TimeSpan.Zero;
    }
}
