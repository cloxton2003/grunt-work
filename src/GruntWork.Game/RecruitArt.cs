using GruntWork.Core;

namespace GruntWork.Game;

// Visual measurements in sprite units, relative to the soles. Never used for collision or reach.
internal readonly record struct Build(int Waist, int Height, int ArmWidth, int ArmLength, int Lean)
{
    public static readonly Build
        Stout = new(43, 31, 20, 33, 1),
        Round = new(54, 34, 22, 33, 0),
        Power = new(45, 37, 26, 40, 2),
        Wiry = new(28, 41, 14, 42, 3),
        Petite = new(32, 27, 15, 28, 1),
        Stooped = new(34, 30, 16, 36, 9),
        Athletic = new(35, 36, 18, 37, 2);
}

internal enum Gait { March, Bound, Scurry, Lumber, Strut, Shuffle }
internal enum Idle { Breathe, Chuckle, Peer, Nod, Swagger, Doze }

internal readonly record struct RecruitArt(int Cell, Build Body, int HeadSize, Gait Walk, Idle Rest)
{
    // Explicit atlas addresses keep faces independent of roster order, profile and dye.
    public static RecruitArt For(Talent talent, int seat = 0) => talent switch
    {
        // All seats start with Steady. Keep the red hair, but not six identical faces.
        Talent.Steady when seat == 1 => new(30, Build.Athletic, 56, Gait.Bound, Idle.Chuckle),
        Talent.Steady when seat == 2 => new(31, Build.Wiry, 49, Gait.Scurry, Idle.Peer),
        Talent.Steady when seat == 3 => new(32, Build.Stout, 59, Gait.Shuffle, Idle.Nod),
        Talent.Steady when seat == 4 => new(33, Build.Petite, 54, Gait.Strut, Idle.Swagger),
        Talent.Steady when seat == 5 => new(34, Build.Round, 61, Gait.Lumber, Idle.Breathe),
        Talent.Steady => new(0, Build.Power, 55, Gait.March, Idle.Breathe),
        Talent.Cute => new(1, Build.Petite, 60, Gait.Bound, Idle.Chuckle),
        Talent.Speedy => new(2, Build.Wiry, 48, Gait.Scurry, Idle.Swagger),
        Talent.Hauler => new(3, Build.Power, 62, Gait.Lumber, Idle.Nod),
        Talent.Smith => new(4, Build.Wiry, 51, Gait.Bound, Idle.Chuckle),
        Talent.Medic => new(5, Build.Stooped, 54, Gait.Shuffle, Idle.Peer),
        Talent.Scout => new(6, Build.Athletic with { ArmLength = 44 }, 54, Gait.Strut, Idle.Peer),
        Talent.Logger => new(7, Build.Stout, 59, Gait.March, Idle.Nod),
        Talent.Miner => new(8, Build.Stooped, 52, Gait.Scurry, Idle.Peer),
        Talent.Chef => new(9, Build.Round, 61, Gait.Bound, Idle.Chuckle),
        Talent.Fletcher => new(10, Build.Athletic, 56, Gait.Strut, Idle.Swagger),
        Talent.Sprinter => new(11, Build.Wiry, 49, Gait.Bound, Idle.Peer),
        Talent.Sniper => new(12, Build.Petite, 53, Gait.Scurry, Idle.Peer),
        Talent.Foreman => new(13, Build.Power, 57, Gait.March, Idle.Nod),
        Talent.Porter => new(14, Build.Round with { ArmWidth = 25 }, 64, Gait.Strut, Idle.Chuckle),
        Talent.Furnace => new(15, Build.Stout, 61, Gait.Lumber, Idle.Breathe),
        Talent.Lucky => new(16, Build.Petite, 58, Gait.Strut, Idle.Swagger),
        Talent.Coach => new(17, Build.Wiry, 52, Gait.Shuffle, Idle.Nod),
        Talent.Trapper => new(18, Build.Athletic, 54, Gait.Bound, Idle.Chuckle),
        Talent.Royal => new(19, Build.Round, 57, Gait.Shuffle, Idle.Swagger),
        Talent.Courier => new(20, Build.Stout, 58, Gait.Bound, Idle.Chuckle),
        Talent.Mason => new(21, Build.Power, 58, Gait.Lumber, Idle.Nod),
        Talent.Ranger => new(22, Build.Stooped with { ArmLength = 41 }, 56, Gait.Shuffle, Idle.Doze),
        Talent.Woodcutter => new(23, Build.Petite, 57, Gait.Bound, Idle.Chuckle),
        Talent.Prospector => new(24, Build.Stout, 56, Gait.Strut, Idle.Breathe),
        Talent.Armorer => new(25, Build.Power, 53, Gait.March, Idle.Peer),
        Talent.Brewer => new(26, Build.Wiry, 50, Gait.Scurry, Idle.Nod),
        Talent.Archer => new(27, Build.Stooped, 55, Gait.Strut, Idle.Swagger),
        Talent.Captain => new(28, Build.Athletic, 56, Gait.March, Idle.Chuckle),
        Talent.Guardian => new(29, Build.Round with { ArmWidth = 27, Lean = 4 }, 60, Gait.Lumber, Idle.Breathe),
        _ => throw new ArgumentOutOfRangeException(nameof(talent))
    };

    public OrcMotion Animate(int frame, bool walking, bool reducedMotion)
    {
        if (reducedMotion) return default;
        float time = frame + Cell * 17;
        if (walking)
        {
            var (period, reach, lift, bounce, roll) = Walk switch
            {
                Gait.March => (28, 5, 6, 2, .05f),
                Gait.Bound => (23, 6, 8, 5, .10f),
                Gait.Scurry => (17, 5, 3, 1, .04f),
                Gait.Lumber => (38, 4, 4, 3, .14f),
                Gait.Strut => (31, 6, 7, 3, .09f),
                Gait.Shuffle => (22, 2, 2, 1, .06f),
                _ => throw new ArgumentOutOfRangeException()
            };
            float phase = time * MathF.Tau / period;
            float step = MathF.Sin(phase);
            return new(step * reach, MathF.Cos(phase) * lift, step * step * bounce,
                step * roll * 13, step * roll, step * reach);
        }

        float cycle = time / 22;
        float breath = MathF.Sin(cycle);
        return Rest switch
        {
            Idle.Breathe => new(Rise: 1.3f * breath, Swing: breath),
            Idle.Chuckle => new(Rise: Math.Abs(MathF.Sin(time / 6)) * (1 + breath), Tilt: breath * .07f),
            Idle.Peer => new(Rise: breath, Sway: 2 * breath, Tilt: .11f * MathF.Cos(cycle)),
            Idle.Nod => new(Rise: breath, Tilt: .10f * MathF.Sin(time / 11)),
            Idle.Swagger => new(Sway: 2 * breath, Tilt: -.1f + breath * .05f, Swing: 3 * breath),
            Idle.Doze => new(Rise: -1 + breath, Tilt: .14f * (1 - breath)),
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}

internal readonly record struct OrcMotion(float Step = 0, float Lift = 0, float Rise = 0,
    float Sway = 0, float Tilt = 0, float Swing = 0);
