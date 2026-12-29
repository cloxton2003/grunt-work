using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class MedalTests
{
    [Fact]
    public void SteamIdentifiersAreUniqueAndIndependentOfDisplayText()
    {
        Assert.Equal(Achievements.All.Count, Achievements.All.Select(MedalSync.ApiName).Distinct().Count());
        var first = Achievements.All[0];
        Assert.Equal(MedalSync.ApiName(first), MedalSync.ApiName(first with { Name = "RENAMED" }));
    }

    [Fact]
    public void SimultaneousToastsEachGetAFullTurnInBoardOrder()
    {
        var toasts = new MedalToasts();
        toasts.Advance(5);
        toasts.Enqueue(Cheat.BigNoggin | Cheat.MandatoryOvertime);
        toasts.Advance(MedalToasts.Duration - .5f);
        Assert.Equal(Cheat.BigNoggin, toasts.Current?.Reward);
        toasts.Enqueue(Cheat.GruntRush);
        toasts.Advance(.5f);
        Assert.Equal(Cheat.MandatoryOvertime, toasts.Current?.Reward);
        Assert.Equal(0, toasts.Age);
        toasts.Advance(MedalToasts.Duration);
        Assert.Equal(Cheat.GruntRush, toasts.Current?.Reward);
        toasts.Advance(MedalToasts.Duration);
        Assert.Null(toasts.Current);
    }

    private sealed class StoreStub : IMedalStore
    {
        public readonly HashSet<string> Unlocked = [];
        public int Reads, Writes;
        public bool Available = true;
        public bool AcceptStore = true;

        public bool TryRead(string id, out bool unlocked)
        {
            Reads++;
            unlocked = Unlocked.Contains(id);
            return Available;
        }

        public bool Unlock(string id) => Unlocked.Add(id);
        public bool Store()
        {
            Writes++;
            return AcceptStore;
        }
    }

    [Fact]
    public void SyncMergesLegacyMilestonesAndSteamMedalsWithoutAwardingScoresOrReplayingUnlocks()
    {
        var store = new StoreStub();
        store.Unlocked.Add("GW_MEDAL_2");
        var sync = new MedalSync(store);
        var game = new Session(new() { Best = 1, Medals = Cheat.GiantGoods });
        sync.Update(game, TimeSpan.Zero);
        Assert.Equal(Cheat.LittleGrunts | Cheat.GiantGoods, game.Settings.Medals);
        Assert.True(game.Dirty);
        Assert.Equal(Cheat.None, game.Earned);
        Assert.Equal(1, game.Settings.Best);
        Assert.Equal(0, game.Settings.EndlessBest);
        Assert.True(store.Unlocked.SetEquals(["GW_MEDAL_1", "GW_MEDAL_2", "GW_MEDAL_32"]));
        Assert.Equal(1, store.Writes);

        game.Settings.Medals |= Cheat.HotPotato;
        sync.Update(game, TimeSpan.FromSeconds(1));
        Assert.Equal(1, store.Writes);
        sync.Stored(true);
        sync.Update(game, TimeSpan.FromSeconds(2));
        Assert.Equal(2, store.Writes);
        Assert.Contains("GW_MEDAL_1024", store.Unlocked);
        sync.Stored(true);
        sync.Update(game, TimeSpan.FromSeconds(3));
        sync.Update(game, TimeSpan.FromMinutes(10));
        Assert.Equal(2, store.Writes);
    }

    [Fact]
    public void FailedReadsStoresAndCallbacksRetryEvenWithSteamCachedUnlocks()
    {
        var game = new Session(new() { Medals = Cheat.BigNoggin });
        var store = new StoreStub { Available = false, AcceptStore = false };
        var sync = new MedalSync(store);
        sync.Update(game, TimeSpan.Zero);
        Assert.Empty(store.Unlocked);
        store.Available = true;
        sync.Update(game, TimeSpan.FromSeconds(1));
        Assert.Equal(0, store.Writes);
        sync.Update(game, TimeSpan.FromMinutes(2));
        Assert.Equal(1, store.Writes);
        store.AcceptStore = true;
        sync.Update(game, TimeSpan.FromMinutes(4));
        Assert.Equal(2, store.Writes);
        sync.Stored(false);
        sync.Update(game, TimeSpan.FromMinutes(6));
        Assert.Equal(3, store.Writes);
        sync.Stored(true);
        sync.Update(game, TimeSpan.FromMinutes(8));
        Assert.Equal(3, store.Writes);
        Assert.Single(store.Unlocked);
    }

    [Fact]
    public void PreviewNeverReadsOrUploadsSteamMedals()
    {
        var store = new StoreStub();
        new MedalSync(store).Update(new Session(new() { Best = 20 }, preview: true), TimeSpan.Zero);
        Assert.Equal(0, store.Reads);
        Assert.Equal(0, store.Writes);
    }
}
