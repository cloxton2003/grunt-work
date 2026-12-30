using System.Net;
using System.Text.Json;
using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public sealed class VoiceProjectTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory();
    private readonly LocalMix mix;
    public VoiceProjectTests() => mix = new(folder.FullName);
    private static readonly Recruit Brick = Roster.All.Single(r => r.Talent == Talent.Hauler);
    private static readonly CastingVoice Steve = new("voice-id", "Steve");
    private string MixPath => Path.Combine(folder.FullName, "mix.json");
    private VoiceProject Project => new(MixPath, mix);

    public void Dispose() => folder.Delete(true);

    [Fact]
    public void EveryRecruitHasDistinctDirectionsAndUniqueLinesForEachMomentButNoInventedVoiceId()
    {
        var notes = new HashSet<string>();
        var lines = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var recruit in Roster.All)
        {
            var profile = Project.Load(recruit);
            Assert.Null(profile.Voice);
            Assert.True(notes.Add(profile.Notes));
            foreach (var moment in Enum.GetValues<VoiceMoment>())
            {
                var suggestions = profile.Scripts[moment].Split("\r\n");
                Assert.True(suggestions.Length >= 2);
                Assert.All(suggestions, text => Assert.True(!string.IsNullOrWhiteSpace(text) && lines.Add(text), text));
            }
        }
        Assert.Contains("Steve", Project.Load(Brick).Notes);
        Assert.Empty(Project.Plan(Roster.All, null));
    }

    [Fact]
    public void PortraitCastingMatchesFullNamesWithoutConfusingSimilarVoices()
    {
        var duke = Roster.All.Single(r => r.Talent == Talent.Royal);
        var other = new CastingVoice("other", "Lord Alistairson - Regal, Refined");
        var chosen = new CastingVoice("chosen", "Lord Alistair – British Aristocrat");
        Assert.Same(chosen, CastingSuggestion.For(duke, [other, chosen]).Voice);

        var mortar = Roster.All.Single(r => r.Talent == Talent.Mason);
        var fjalar = new CastingVoice("dwarf", "Fjalar – Gruff Scottish Dwarf Warrior");
        Assert.Same(fjalar, CastingSuggestion.For(mortar, [new("old", "Adam - Deep"), fjalar]).Voice);
    }

    [Fact]
    public async Task ExamplesUseAnUnauthenticatedGetAndNeverFallBackToSynthesis()
    {
        using var api = new HttpClient(new FakeHandler(_ => Json("""
            {"voices":[
              {"voice_id":"one","name":"Oak","labels":{"description":"deep, booming"},"preview_url":"https://cdn.example.com/oak.mp3"},
              {"voice_id":"two","name":"Birch","preview_url":"http://invalid.example.com/example.mp3"},
              {"voice_id":"three","name":"Rose","description":"sweet, playful"}
            ]}
            """)));
        var voices = await new ElevenLabs(api, "test-key").ListVoices(default);
        var oak = voices.Single(v => v.Name == "Oak");
        Assert.Same(oak, CastingSuggestion.For(Brick, voices).Voice);
        Assert.Same(Steve, CastingSuggestion.For(Brick, [oak, Steve]).Voice);
        Assert.Equal("Rose", CastingSuggestion.For(Roster.All.Single(r => r.Talent == Talent.Cute), voices).Voice?.Name);
        Assert.All(Roster.All, recruit =>
        {
            var offline = CastingSuggestion.For(recruit, []);
            Assert.NotEmpty(offline.Style);
            Assert.Null(offline.Voice);
        });
        Project.Save(Brick, Project.Load(Brick) with { Voice = oak });
        Assert.Equal(new CastingVoice("one", "Oak"), Project.Load(Brick).Voice);

        int requests = 0;
        using var samples = new HttpClient(new SampleHandler(request =>
        {
            requests++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://cdn.example.com/oak.mp3", request.RequestUri?.AbsoluteUri);
            Assert.False(request.Headers.Contains("xi-api-key"));
            return Clip();
        }));
        Assert.NotEmpty(await ElevenLabs.DownloadExample(samples, oak, default));
        foreach (var voice in voices.Where(v => v != oak))
            await Assert.ThrowsAsync<InvalidOperationException>(() => ElevenLabs.DownloadExample(samples, voice, default));
        Assert.Equal(1, requests);
    }

    [Fact]
    public void SingleLineReviewNeverIncludesOtherRowsOrMoments()
    {
        var profile = Project.Load(Brick) with { Voice = Steve };
        profile.Scripts[VoiceMoment.Selection] = "First\r\n Second \nSecond";
        profile.Scripts[VoiceMoment.Victory] = "Second";
        Project.Save(Brick, profile);
        var take = Assert.Single(Project.Plan([Brick], VoiceMoment.Selection, "Second"));
        Assert.Equal("Second", take.Text);
        Assert.Equal(VoiceMoment.Selection, take.Cue.Moment);
        Assert.Empty(Project.Plan([Brick], VoiceMoment.Selection, "Removed"));
    }

    [Fact]
    public async Task VoiceLookupUsesAuthenticatedPagesAndPreservesDistinctIdsWithTheSameName()
    {
        int pages = 0;
        using var http = new HttpClient(new FakeHandler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/v2/voices", request.RequestUri!.AbsolutePath);
            if (++pages == 1)
                return Json("""{"voices":[{"voice_id":"first","name":"Steve"}],"has_more":true,"next_page_token":"a+b"}""");
            Assert.Contains("next_page_token=a%2Bb", request.RequestUri.Query);
            return Json("""{"voices":[{"voice_id":"other","name":"Steve"}],"has_more":false}""");
        }));
        var voices = await new ElevenLabs(http, "test-key").ListVoices(default);
        Assert.Equal(2, pages);
        Assert.Equal(["first", "other"], voices.Select(v => v.Id));
    }

    [Fact]
    public void IdenticalPreCommercialTakesAreNotReused()
    {
        var project = Project;
        project.Save(Brick, project.Load(Brick) with { Voice = Steve });
        var take = project.Plan([Brick], VoiceMoment.Selection).First();
        string legacyFolder = take.Cue.Folder(Path.Combine(folder.FullName, "Generated"));
        Directory.CreateDirectory(legacyFolder);
        string legacy = Path.Combine(legacyFolder, Path.GetFileName(take.Path));
        File.WriteAllText(legacy, "old recording");

        var planned = Assert.Single(project.Plan([Brick], VoiceMoment.Selection, take.Text));
        Assert.False(planned.Cached);
        Assert.NotEqual(legacy, planned.Path);
    }

    [Fact]
    public async Task NewTakesAppendToDefaultsPreserveLevelsAndResumeWithoutRebilling()
    {
        var project = Project;
        var script = project.Load(Brick) with { Notes = "Quietly!", Voice = Steve };
        script.Scripts[VoiceMoment.Field] = "  Gate need hug?  \n\nGate need hug?\r\nOops. Me broke it.";
        project.Save(Brick, script);
        var saved = project.Load(Brick);
        Assert.Equal(script.Notes, saved.Notes);
        Assert.Equal(Steve, saved.Voice);
        Assert.Equal(script.Scripts, saved.Scripts);
        var planned = project.Plan(Roster.All, VoiceMoment.Field);
        Assert.Equal(["Gate need hug?", "Oops. Me broke it."], planned.Select(t => t.Text));
        var take = planned.First();
        var slot = Slot.Voice(take.Cue);
        var original = Path.Combine(Directory.CreateDirectory(take.Cue.Folder(folder.FullName)).FullName, "original.wav");
        File.WriteAllText(original, "unchanged");
        mix[slot] = new(45);
        int requests = 0;
        using var http = new HttpClient(new FakeHandler(request =>
        {
            requests++;
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/v1/text-to-speech/voice-id?output_format=mp3_44100_128", request.RequestUri!.PathAndQuery);
            using var body = JsonDocument.Parse(request.Content!.ReadAsStream());
            Assert.Equal(2, body.RootElement.EnumerateObject().Count());
            Assert.Equal(take.Text, body.RootElement.GetProperty("text").GetString());
            Assert.Equal(VoiceProfile.DefaultModel, body.RootElement.GetProperty("model_id").GetString());
            return Clip();
        }));
        var api = new ElevenLabs(http, "test-key");
        await project.Record(take, api, default);
        var entry = LocalMix.Load(MixPath)[slot];
        Assert.Equal(45, entry.Level);
        Assert.Equal([original, take.Path], entry.Files);
        Assert.Equal("unchanged", File.ReadAllText(original));
        Assert.Equal(planned.Last(), Assert.Single(Project.Plan([Brick], VoiceMoment.Field)));

        mix[slot] = new(30, []);
        var reuse = project.Plan([Brick], VoiceMoment.Field).First();
        Assert.True(reuse.Cached);
        await project.Record(reuse, null, default);
        Assert.Equal([take.Path], mix[slot].Files);
        Assert.Equal(1, requests);
        project.Save(Brick, saved with { Voice = new("other-id", "Steve") });
        Assert.NotEqual(take.Path, project.Plan([Brick], VoiceMoment.Field).First().Path);
        project.Save(Brick, saved with { Model = "eleven_v3" });
        Assert.NotEqual(take.Path, project.Plan([Brick], VoiceMoment.Field).First().Path);
        Assert.DoesNotContain("test-key", File.ReadAllText(MixPath));
        Assert.DoesNotContain("test-key", File.ReadAllText(Path.Combine(folder.FullName, "Profiles", "BRICK.json")));
    }

    [Fact]
    public void CastPlanUsesOnlyAssignedProfilesAndTheirOwnScripts()
    {
        var project = Project;
        var pip = Roster.All.Single(r => r.Talent == Talent.Cute);
        project.Save(Brick, project.Load(Brick) with { Voice = Steve });
        var second = project.Load(pip) with { Voice = new("pip-id", "Pip voice"), Model = "eleven_v3" };
        second.Scripts[VoiceMoment.Field] = "";
        project.Save(pip, second);
        var plan = project.Plan(Roster.All, null);
        Assert.Equal(14, plan.Count);
        Assert.Equal(14, plan.Select(t => t.Path).Distinct().Count());
        Assert.All(plan.Where(t => t.Cue.Character == pip), take =>
        {
            Assert.NotEqual(VoiceMoment.Field, take.Cue.Moment);
            Assert.Equal(second.Voice, take.Voice);
            Assert.Equal(second.Model, take.Model);
        });
        Assert.All(project.Plan(Roster.All, VoiceMoment.Field), take => Assert.Equal(Steve, take.Voice));
    }

    [Fact]
    public async Task EmptySuccessResponseDoesNotPoisonTheTakeCache()
    {
        var project = Project;
        project.Save(Brick, project.Load(Brick) with { Voice = Steve });
        var take = project.Plan([Brick], VoiceMoment.Selection).First();
        using var http = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        await Assert.ThrowsAsync<InvalidDataException>(() => project.Record(take, new(http, "test-key"), default));
        Assert.False(File.Exists(take.Path));
        Assert.False(File.Exists(MixPath));
        Assert.Equal(take, project.Plan([Brick], VoiceMoment.Selection).First());
    }

    [Fact]
    public async Task FailedMixWritePreservesPaidClipAndRollsBackAssignment()
    {
        Directory.CreateDirectory(MixPath);
        var project = Project;
        project.Save(Brick, project.Load(Brick) with { Voice = Steve });
        var take = project.Plan([Brick], null).First();
        using var http = new HttpClient(new FakeHandler(_ => Clip()));
        var failure = await Record.ExceptionAsync(() => project.Record(take, new(http, "test-key"), default));
        Assert.True(failure is IOException or UnauthorizedAccessException, failure?.ToString());
        Assert.Null(mix[Slot.Voice(take.Cue)].Files);
        Assert.True(project.Plan([Brick], null).First().Cached);
    }

    [Fact]
    public async Task CancelledOrRejectedRequestsNeverAttachClipsOrEchoErrors()
    {
        var project = Project;
        project.Save(Brick, project.Load(Brick) with { Voice = Steve });
        var take = project.Plan([Brick], null).First();
        int requests = 0;
        using var http = new HttpClient(new FakeHandler(_ =>
        {
            requests++;
            return new(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("""{"detail":{"status":"quota_exceeded","message":"test-key"}}""")
            };
        }));
        var api = new ElevenLabs(http, "test-key");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => project.Record(take, api, new(true)));
        var failure = await Assert.ThrowsAsync<HttpRequestException>(() => project.Record(take, api, default));
        Assert.Contains("credits", failure.Message);
        Assert.DoesNotContain("test-key", failure.Message);
        Assert.Equal(1, requests);
        Assert.False(File.Exists(take.Path));
        Assert.False(File.Exists(MixPath));
        Assert.Null(mix[Slot.Voice(take.Cue)].Files);
    }

    private static HttpResponseMessage Json(string content) => new() { Content = new StringContent(content) };

    private static HttpResponseMessage Clip() => new() { Content = new ByteArrayContent(TestAudio.Mp3()) };

    private sealed class SampleHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("https", request.RequestUri!.Scheme);
            Assert.Equal("api.elevenlabs.io", request.RequestUri.Host);
            Assert.Equal("test-key", request.Headers.GetValues("xi-api-key").Single());
            return Task.FromResult(respond(request));
        }
    }
}
