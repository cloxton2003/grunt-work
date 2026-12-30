namespace GruntWork.Core;

public enum Foe { Knight, Hound, Shield, Ogre, Sapper, Ram, Troll, Captain, King, Infantry, FireArcher, Engineer, Drummer, Giant, Engine }
public record Assault(int Groups, string Pack, Foe? Boss = null, int Interval = 0)
{
    public string Advice
    {
        get
        {
            if (Boss is Foe boss) return $"{boss} / LOAD ORE";
            if (Pack.Contains('G')) return "GIANTS / LOAD ORE";
            if (Pack.Contains('E')) return "ENGINEERS / LOAD ORE";
            if (Pack.Contains('I')) return "ARMOUR / LOAD ORE";
            if (Pack.Contains('D')) return "SAPPERS / GUARD THE FORGE";
            if (Pack.Contains('F')) return "FIRE ARCHERS / READY WATER";
            if (Pack.Contains('W') || Pack.Contains('H') && Interval is > 0 and <= 42) return "HORDE / BANK OIL";
            return Pack.Contains('H') ? "HOUNDS / LOAD BOTH TOWERS" : "STOCK ARROWS";
        }
    }
}
public static partial class Catalog
{
    // Each pair is a group. Positive gaps bunch attackers into flurries of three groups.
    public static readonly Assault[] Waves =
    [
        new(7, "KK"), new(9, "KKKK", Interval: 42), new(11, "KKHK", Interval: 36),
        new(10, "ISHHKHKH", Interval: 54), new(7, "KHHKSK", Foe.Ram),
        new(12, "WHHHKHHK", Interval: 30), new(10, "ISDKHHFK"), new(11, "FSKHKHSS", Interval: 66),
        new(10, "EKHHIKHK"), new(8, "HHKHOW", Foe.Troll, 50),
        new(13, "WHKSHHKO", Interval: 40), new(10, "GSKHKHFK"), new(12, "EHHDKS", Interval: 70),
        new(12, "SIHHWHKF"), new(8, "KHKHFS", Foe.Captain, 38),
        new(14, "DHHSHKWF", Interval: 35), new(11, "GKESHHKH"), new(15, "WHHSOHKS", Interval: 32),
        new(12, "GFIKESHHKH", Interval: 82), new(9, "HHKSEKWH", Foe.King, 55)
    ];
    public static Foe Unit(char code) => code switch
    {
        'K' => Foe.Knight,
        'H' => Foe.Hound,
        'S' => Foe.Shield,
        'O' => Foe.Ogre,
        'D' => Foe.Sapper,
        'I' => Foe.Infantry,
        'F' => Foe.FireArcher,
        'E' => Foe.Engineer,
        'W' => Foe.Drummer,
        'G' => Foe.Giant,
        _ => throw new ArgumentOutOfRangeException(nameof(code))
    };
}
