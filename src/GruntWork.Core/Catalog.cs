namespace GruntWork.Core;

public enum Perk { Back, Boots, Lumber, Vein, Bellows, Hands, Reach, Stitch, Sprint, Patch, Fire, Heads, Toss, Smelt, Luck, Rally, Thorns }
public enum Fortress { Gate, Magazine, Gears, Chute }
public enum Foe { Knight, Hound, Shield, Ogre, Sapper, Ram, Troll, Captain, King }
public record Upgrade(string Name, int Cap, string Benefit, int Step, int Wave = 1);
public record Assault(int Groups, string Pack, Foe? Boss = null, int Interval = 0);
public static class Catalog
{
    public static readonly Upgrade[] Perks =
    [
        new("STRONG BACK",3,"CARRY",1), new("QUICK BOOTS",3,"SPEED %",13),
        new("LUMBERJACK",2,"LOG",1), new("DEEP VEIN",2,"ORE",1),
        new("BELLOWS",3,"FORGE %",200), new("BUSY HANDS",3,"WORK %",85),
        new("LONG REACH",2,"REACH",15), new("DOUBLE STITCH",3,"BUNDLE",1),
        new("HOT FEET",3,"DASH TICKS",75), new("PATCH EXPERT",3,"HEAL",15,2),
        new("FIRESTARTER",3,"RANGE",12,3), new("BROADHEADS",3,"PIERCE",1),
        new("LONG TOSS",1,"RANGE X",2), new("HOT POCKET",1,"SMELT ORE",1),
        new("LUCKY FIND",1,"2X HARVEST",1), new("TEAM SPIRIT",1,"ALLY WORK",1),
        new("SPIKED KIT",1,"THORNS",1,2)
    ];
    public static readonly Upgrade[] Forts =
    [
        new("IRON GATE",5,"GATE HP",60), new("DEEP QUIVER",5,"AMMO",12),
        new("GEARS",5,"SPEED %",32), new("ORE CHUTE",1,"ORE / 10S",1)
    ];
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
