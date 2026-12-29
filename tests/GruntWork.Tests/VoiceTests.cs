using System.Numerics;
using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class VoiceTests
{
    [Fact]
    public void ManagerKeepsSeparatePlaylistsForEachCharacterAndMoment()
    {
        var slots = Slot.All(Bus.Voices).ToArray();
        Assert.Equal(Roster.All.Length * 4, slots.Select(slot => slot.Key).Distinct().Count());
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var pick = Slot.Voice(new(Roster.All[1], VoiceMoment.Selection));
            var field = Slot.Voice(new(Roster.All[1], VoiceMoment.Field));
            var directory = folder.CreateSubdirectory("Voices/PIP/Selection");
            string clip = Path.Combine(directory.FullName, "hello.WAV");
            File.WriteAllText(clip, "");
            Assert.Equal([clip], pick.Defaults(folder.FullName));
            Assert.Empty(field.Defaults(folder.FullName));

            var mix = new LocalMix();
            mix[pick] = new(100, []);
            mix[field] = new(65, [clip, Path.Combine(folder.FullName, "extra.ogg")]);
            string path = Path.Combine(folder.FullName, "mix.json");
            mix.Save(path);
            var loaded = LocalMix.Load(path);
            Assert.Empty(loaded[pick].Files!);
            Assert.Equal(65, loaded[field].Level);
            Assert.Equal(mix[field].Files, loaded[field].Files);
            Assert.Null(loaded[Slot.Voice(new(Roster.All[0], VoiceMoment.Field))].Files);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void ReadyQueuesSimultaneousPicksButBrowsingAndHoldingDoNotRepeat()
    {
        var game = new Session(new());
        var voices = new VoiceDirector(_ => true);
        Reading first = new("1", "1", default), second = new("2", "2", default);
        VoiceCue? Step(Reading a, Reading b, bool busy = false)
        {
            var before = game.Page;
            game.Tick([a, b]);
            return voices.Step(game, before, busy, false);
        }

        for (int i = 0; i < 3; i++)
        {
            Assert.Null(Step(first with { A = true }, second with { A = true }));
            Assert.Null(Step(first, second));
        }
        Assert.Equal(Page.Lobby, game.Page);
        Assert.Null(Step(first, second with { Stick = Vector2.UnitX }));
        Assert.Equal(new VoiceCue(Roster.All[0], VoiceMoment.Selection),
            Step(first with { A = true }, second with { Start = true }));
        Assert.Null(Step(first, second, busy: true));
        Assert.Equal(new VoiceCue(Roster.All[1], VoiceMoment.Selection), Step(first, second));
        Assert.Null(Step(first, second));
        Assert.Null(Step(first, second with { B = true }));
        Assert.Null(Step(first, second with { A = true }, busy: true));
        Assert.Equal(new VoiceCue(Roster.All[1], VoiceMoment.Selection), Step(first with { A = true }, second));
        Assert.Equal(Page.Yard, game.Page);
    }

    [Fact]
    public void SiegeUsesQuietFieldTimeAndAnnouncesEachUpgradeAndWinOnce()
    {
        var game = new Session(new(), seed: 19);
        var demo = new Playback(full: true);
        var voices = new VoiceDirector(_ => true);
        int rounds = 0, upgrades = 0, wins = 0, chatter = 0;
        for (int tick = 0; tick < 100000 && game.Page != Page.Results; tick++)
        {
            var before = game.Page;
            game.Tick(demo.Step(game));
            int clock = game.World?.Clock ?? -1;
            // Keep the channel occupied through the first possible chatter window.
            bool busy = game.Page == Page.Yard && clock < 29 * Siege.TickRate;
            var cue = voices.Step(game, before, busy, clock == 29 * Siege.TickRate);
            if (cue?.Moment == VoiceMoment.Field)
            {
                Assert.Equal(Page.Yard, game.Page);
                Assert.True(clock >= 34 * Siege.TickRate);
                chatter++;
            }
            if (before == Page.Yard && game.Page == Page.Cards) rounds++;
            if (cue?.Moment == VoiceMoment.LevelUp)
            {
                Assert.Equal(Page.Cards, game.Page);
                Assert.NotEqual(Page.Cards, before);
                upgrades++;
            }
            if (cue?.Moment == VoiceMoment.Victory)
            {
                Assert.Equal(Page.Results, game.Page);
                wins++;
            }
        }
        Assert.True(chatter > 0);
        Assert.True(rounds > 0);
        Assert.Equal(rounds, upgrades);
        Assert.Equal(1, wins);
        Assert.Null(voices.Step(game, Page.Results, false, false));
    }
}
