using System.Reflection;
using GruntWork.Core;
using Steamworks;

namespace GruntWork.Game;

internal sealed class SteamAchievements : IMedalStore, IDisposable
{
    private readonly MedalSync sync;
    private readonly Callback<UserStatsStored_t> stored;
    public string Account { get; }
    public bool Synced => sync.Synced;

    private SteamAchievements(uint appId, ulong account)
    {
        Account = account.ToString(System.Globalization.CultureInfo.InvariantCulture);
        sync = new(this);
        stored = Callback<UserStatsStored_t>.Create(result =>
        {
            if (result.m_nGameID == appId) sync.Stored(result.m_eResult == EResult.k_EResultOK);
        });
    }

    public static SteamAchievements? Connect(string[] args)
    {
        if (args.Contains("--capture") || args.Contains("--preview-cheats") || args.Contains("--input-test"))
            return null;
        var configured = typeof(SteamAchievements).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == "GruntWorkSteamAppId");
        if (!uint.TryParse(configured?.Value, out uint appId) || appId == 0) return null;

        try
        {
            if (!SteamAPI.Init()) return null;
            var account = SteamUser.GetSteamID();
            if (SteamUtils.GetAppID().m_AppId == appId && account.IsValid())
                return new(appId, account.m_SteamID);
            SteamAPI.Shutdown();
        }
        catch (Exception error) when (error is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            System.Diagnostics.Trace.TraceWarning($"Steam unavailable: {error.Message}");
        }
        return null;
    }

    public void Update(Session session, TimeSpan now)
    {
        SteamAPI.RunCallbacks();
        sync.Update(session, now);
    }

    public bool TryRead(string id, out bool unlocked) => SteamUserStats.GetAchievement(id, out unlocked);
    public bool Unlock(string id) => SteamUserStats.SetAchievement(id);
    public bool Store() => SteamUserStats.StoreStats();

    public void Dispose()
    {
        stored.Dispose();
        SteamAPI.Shutdown();
    }
}
