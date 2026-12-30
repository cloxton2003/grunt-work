using GruntWork.Core;
using Microsoft.Xna.Framework.Audio;

namespace GruntWork.Game;

internal static class StationSounds
{
    private const int Rate = 22050;

    // Layer short transients, damped resonances and filtered debris at load time.
    public static SoundEffect? Create(Sound cue)
    {
        var random = new Random(873 + (int)cue);
        var mix = new double[Rate];
        int length = 0;
        switch (cue)
        {
            case Sound.Launch:
                Burst(0, .09, 1.1, .49);
                Ring(0, 173, .075, .76, -97);
                Ring(.026, 82, .17, 1.1, -43);
                Burst(.034, .62, .85, .12);
                Ring(.08, 341, .08, .3, -192);
                break;
            case Sound.Whistle:
                Burst(0, .65, .42, .55, .12);
                Ring(.02, 1430, .25, .13, -960);
                Ring(.06, 1485, .22, .09, -1010);
                break;
            case Sound.Crush:
            case Sound.Shatter:
                if (cue == Sound.Crush)
                {
                    Ring(0, 106, .145, .95, -60);
                    Burst(0, .49, 1.3, .19);
                }
                else Ring(0, 1143, .09, .52, -110);
                for (int i = 0; i < 13; i++)
                {
                    double at = random.NextDouble() * .36;
                    Burst(at, .07, .7 - at, .82);
                    Ring(at, random.Next(290, 1870), .031, .22);
                }
                break;
            case Sound.Stomp:
                Burst(0, .14, .38, .15);
                Ring(0, 81, .07, .46, -35);
                break;
            case Sound.Drum:
                Burst(0, .018, .55, .65);
                Ring(0, 125, .105, .9, -45);
                Ring(.002, 203, .052, .35, -25);
                break;
            case Sound.Chop:
                Burst(0, .025, 1.3, .95);
                Ring(0, 152, .048, .85, -65);
                Ring(.003, 328, .032, .48, -60);
                Ring(.018, 76, .074, .45);
                // Dry wood splits after the initial thunk.
                for (int i = 0; i < 9; i++)
                    Burst(.022 + random.NextDouble() * .15, .018, .47 - i * .035, .71);
                break;
            case Sound.Mine:
                Burst(0, .052, 1, .91);
                Ring(0, 213, .046, .73);
                Ring(.002, 1380, .136, .37);
                Ring(0, 2257, .083, .25);
                Ring(.008, 3680, .061, .14);
                for (int i = 1; i <= 5; i++)
                    Burst(.04 * i, .03, .48 / i, .78);
                break;
            case Sound.Forge:
                Ring(0, 440, .14, .35);
                Ring(0, 1127, .23, .29);
                Ring(0, 2780, .11, .21);
                Burst(0, .05, 1, .92);
                Burst(.04, .68, .46, .72, .06);
                break;
            case Sound.Pickup:
                Burst(0, .145, .66, .42, .022);
                Ring(.02, 223, .04, .46, 80);
                Ring(.07, 473, .035, .24, 120);
                break;
            case Sound.Splash:
            case Sound.Quench:
                Burst(0, .14, .95, .22, .02);
                for (int i = 0; i < 9; i++)
                    Ring(.012 * i, random.Next(310, 850), .023, .28, 430);
                Burst(.04, cue == Sound.Quench ? .65 : .25, .58, .94, .06);
                break;
            case Sound.GatePatch:
            case Sound.Unload:
            case Sound.Hammer:
                for (int i = 0; i < 2; i++)
                {
                    double at = i * (cue == Sound.Unload ? .073 : .155);
                    Ring(at, 122 + i * 32, .064, .65, -50);
                    Ring(at, 391 + i * 56, .023, .36);
                    Burst(at, .07, .93, .65);
                }
                break;
            case Sound.Bind:
                Burst(0, .125, .7, .68, .04);
                for (int i = 0; i < 6; i++)
                    Ring(.07 + i * .014, 730 + random.Next(530), .023, .33, -80);
                Ring(.13, 220, .075, .32, 100);
                break;
            case Sound.Scoop:
            case Sound.Stir:
                Burst(0, .42, .86, .14, .045);
                for (int i = 0; i < 8; i++)
                {
                    double pitch = (cue == Sound.Scoop ? 105 : 245) + random.Next(145);
                    Ring(i * .049, pitch, .034, .51, pitch * 1.8);
                }
                break;
            default: return null;
        }

        var pcm = new byte[length * 2];
        for (int i = 0; i < length; i++)
            BitConverter.TryWriteBytes(pcm.AsSpan(i * 2), (short)(30100 * Math.Tanh(mix[i])));
        return new(pcm, Rate, AudioChannels.Mono);

        void Ring(double start, double hz, double decay, double level, double slide = 0)
        {
            int first = (int)(start * Rate);
            int end = Math.Min(mix.Length, first + (int)(6 * decay * Rate));
            length = Math.Max(length, end);
            double phase = 0;
            for (int i = first; i < end; i++)
            {
                double t = (i - first) / (double)Rate;
                phase += Math.Tau * (hz + slide * (1 - Math.Exp(-t / decay))) / Rate;
                mix[i] += level * Math.Sin(phase) * Math.Exp(-t / decay);
            }
        }

        void Burst(double start, double seconds, double level, double filter, double attack = .001)
        {
            int first = (int)(start * Rate), end = (int)((start + seconds) * Rate);
            length = Math.Max(length, end);
            double value = 0;
            for (int i = first; i < end; i++)
            {
                double t = (i - first) / (double)Rate;
                value += filter * (2 * random.NextDouble() - 1 - value);
                mix[i] += value * level * Math.Min(1, t / attack) * Math.Pow(1 - t / seconds, 2);
            }
        }
    }
}
