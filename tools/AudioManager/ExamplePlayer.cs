using GruntWork.Game;
using Microsoft.Xna.Framework;

internal sealed class ExamplePlayer
{
    private static readonly HttpClient Samples = new() { MaxResponseContentBufferSize = 10 * 1024 * 1024 };
    private CancellationTokenSource? playback;
    public bool Playing => playback != null;

    public void Stop()
    {
        playback?.Cancel();
        playback = null;
    }

    // Return false when a selection change or stop supersedes this preview.
    public async Task<bool> Play(CastingVoice voice)
    {
        Stop();
        using var source = new CancellationTokenSource();
        playback = source;
        try
        {
            var bytes = await ElevenLabs.DownloadExample(Samples, voice, source.Token);
            source.Token.ThrowIfCancellationRequested();
            using var track = new MusicTrack("example.mp3", new MemoryStream(bytes, writable: false));
            while (true)
            {
                FrameworkDispatcher.Update();
                if (!track.Update(.03f, 1, 1)) return true;
                await Task.Delay(30, source.Token);
                source.Token.ThrowIfCancellationRequested();
            }
        }
        catch (Exception) when (source.IsCancellationRequested) { return false; }
        finally
        {
            if (playback == source) playback = null;
        }
    }
}
