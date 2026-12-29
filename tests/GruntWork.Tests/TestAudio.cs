namespace GruntWork.Tests;

internal static class TestAudio
{
    public static byte[] Mp3(bool stereo = false)
    {
        // Silent MPEG-1 Layer III frames: 128 kbps, 44.1 kHz, no padding.
        const int frameSize = 144 * 128000 / 44100;
        var bytes = new byte[frameSize * 4];
        for (int offset = 0; offset < bytes.Length; offset += frameSize)
            new byte[] { 0xff, 0xfb, 0x90, stereo ? (byte)0 : (byte)0xc0 }.CopyTo(bytes, offset);
        return bytes;
    }
}
