using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using NLayer;

namespace GruntWork.Game;

internal sealed record CastingVoice([property: JsonPropertyName("voice_id")] string Id, string Name)
{
    [JsonIgnore]
    public bool Valid => !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Id) &&
        Id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public override string ToString() => $"{Name}  /  {Id}";
}

internal sealed class ElevenLabs(HttpClient http, string key)
{
    private const string Api = "https://api.elevenlabs.io";

    private sealed record PageResult(CastingVoice[] Voices,
        [property: JsonPropertyName("has_more")] bool HasMore,
        [property: JsonPropertyName("next_page_token")] string? NextPageToken);

    public async Task<CastingVoice[]> ListVoices(CancellationToken cancellation)
    {
        var voices = new List<CastingVoice>();
        var tokens = new HashSet<string>();
        string url = $"{Api}/v2/voices?page_size=100";
        string next = url;
        while (true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, next);
            using var response = await Send(request, cancellation);
            var page = await response.Content.ReadFromJsonAsync<PageResult>(cancellation);
            if (page?.Voices == null || page.Voices.Any(voice => voice is not { Valid: true }))
                throw new InvalidDataException("ElevenLabs returned an invalid voice list.");
            voices.AddRange(page.Voices);
            if (!page.HasMore) break;
            if (string.IsNullOrWhiteSpace(page.NextPageToken) || !tokens.Add(page.NextPageToken))
                throw new InvalidDataException("Could not finish loading the ElevenLabs voice list.");
            next = url + "&next_page_token=" + Uri.EscapeDataString(page.NextPageToken);
        }
        return voices.DistinctBy(voice => voice.Id).OrderBy(voice => voice.Name).ToArray();
    }

    public async Task<byte[]> Speak(CastingVoice voice, string model, string text, CancellationToken cancellation)
    {
        if (!voice.Valid || !VoiceProfile.Models.Contains(model) || string.IsNullOrWhiteSpace(text))
            throw new InvalidDataException("Choose a voice, model and non-empty line.");
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"{Api}/v1/text-to-speech/{voice.Id}?output_format=mp3_44100_128")
        {
            Content = JsonContent.Create(new { text, model_id = model })
        };
        request.Headers.Accept.ParseAdd("audio/mpeg");
        using var response = await Send(request, cancellation);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellation);
        if (bytes.Length == 0) throw new InvalidDataException("ElevenLabs returned empty audio.");
        // Decode with the same reader as MusicTrack before committing a paid take to the cache.
        using var stream = new MemoryStream(bytes);
        using var audio = new MpegFile(stream);
        if (audio.SampleRate != 44100 || audio.Channels is not (1 or 2) || audio.ReadSamples(new float[4096], 0, 4096) == 0)
            throw new InvalidDataException("ElevenLabs did not return a playable 44.1 kHz MP3.");
        return bytes;
    }

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Any(c => c < '!' || c > '~'))
            throw new InvalidOperationException("Set a valid ElevenLabs API key first.");
        request.Headers.Add("xi-api-key", key);
        var response = await http.SendAsync(request, cancellation);
        if (response.IsSuccessStatusCode) return response;

        // Never display a raw response: it can echo request data or credentials.
        using (response)
        {
            string? code = null;
            try
            {
                using var error = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(cancellation));
                if (error.RootElement.ValueKind == JsonValueKind.Object &&
                    error.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.Object &&
                    detail.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.String)
                    code = status.GetString();
            }
            catch (JsonException) { /* Non-JSON gateway error; fall back to the HTTP status. */ }
            string reason = (code, response.StatusCode) switch
            {
                ("quota_exceeded", _) or (_, HttpStatusCode.PaymentRequired) => "Check your remaining credits and key spending limit.",
                ("missing_permissions", _) or (_, HttpStatusCode.Forbidden) => "Check Voices: Read, Text to Speech access and your subscription.",
                ("voice_not_found", _) or (_, HttpStatusCode.NotFound) => "Reload voices and check the saved voice assignment.",
                (_, HttpStatusCode.Unauthorized) => "Check your API key and permissions.",
                (_, HttpStatusCode.TooManyRequests) => "Rate limit reached. Wait before resuming.",
                (_, HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity) => "Check the voice, model and line length.",
                _ => "Request failed. Check ElevenLabs before resuming."
            };
            throw new HttpRequestException($"ElevenLabs ({(int)response.StatusCode}): {reason}");
        }
    }
}
