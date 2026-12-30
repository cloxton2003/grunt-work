namespace GruntWork.Game;

// Recruit lines stream until stopped; station calls play once at a known pitch.
internal sealed class SpeechDucking
{
    private float callRemaining;
    private float depth;

    public void StartCall(float seconds) => callRemaining = Math.Max(callRemaining, seconds);

    public float Update(float seconds, bool recruitSpeaking)
    {
        bool speaking = recruitSpeaking || callRemaining > 0;
        callRemaining = Math.Max(0, callRemaining - seconds);
        depth = Math.Clamp(depth + (speaking ? seconds / .05f : -seconds / .4f), 0, 1);
        return 1 - .44f * depth;
    }
}
