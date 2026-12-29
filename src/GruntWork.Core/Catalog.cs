namespace GruntWork.Core;

public enum Foe { Knight, Hound, Shield, Ogre, Sapper, Ram, Troll, Captain, King }
public record Assault(int Groups, string Pack, Foe? Boss = null, int Interval = 0);
public static partial class Catalog
{
    // Each pair is a group. Positive gaps bunch attackers into flurries of three groups.
    public static readonly Assault[] Waves =
    [
        new(7,"KK"), new(9,"KKKK",Interval:42), new(11,"KKHK"),
        new(10,"SHHHOKKH",Interval:54), new(7,"KHHKSK",Foe.Ram),
        new(12,"HHHHKSHK",Interval:30), new(10,"OSDKHH"), new(12,"SSKHKH",Interval:66),
        new(11,"OOHHKKHK"), new(8,"HHKHOK",Foe.Troll,50),
        new(14,"HHKSHHKO",Interval:40), new(11,"OSKSSH"), new(12,"HHOOKS",Interval:70),
        new(13,"SKHHOHKS"), new(8,"KHKHHS",Foe.Captain,38),
        new(15,"DHHSHKOK",Interval:58), new(12,"OODSHH"), new(15,"KHHSOHKS",Interval:32),
        new(13,"OHSKOSHH",Interval:82), new(9,"HHKSOK",Foe.King,55)
    ];
    public static Foe Unit(char code) => code switch
    {
        'K' => Foe.Knight,
        'H' => Foe.Hound,
        'S' => Foe.Shield,
        'O' => Foe.Ogre,
        'D' => Foe.Sapper,
        _ => throw new ArgumentOutOfRangeException(nameof(code))
    };
}
