namespace GruntWork.Core;

public enum Perk { Back, Boots, Lumber, Vein, Bellows, Hands, Reach, Stitch, Sprint, Patch, Fire, Heads, Toss, Smelt, Luck, Rally, Thorns }
public enum Fortress { Gate, Magazine, Gears, Chute }
public enum Foe { Knight, Hound, Shield, Ogre, Sapper, Ram, Troll, Captain, King }
public record Upgrade(string Name, int Cap, string Benefit, int Step, int Wave = 1, string Detail = "");
public record Assault(int Groups, string Pack, Foe? Boss = null, int Interval = 0);
public static class Catalog
{
    public static readonly Upgrade[] Perks =
    [
        new("STRONG BACK",3,"CARRY",1, Detail: "1 MORE ITEM"), new("QUICK BOOTS",3,"RUN",13, Detail: "13% FASTER"),
        new("LUMBERJACK",2,"CHOP",1, Detail: "1 MORE LOG"), new("DEEP VEIN",2,"MINE",1, Detail: "1 MORE ORE"),
        new("BELLOWS",3,"MAKE IRON",200, Detail: "FASTER"), new("BUSY HANDS",3,"WORK FASTER",85, Detail: "AT BENCHES"),
        new("LONG REACH",2,"DROP FROM",15, Detail: "FARTHER AWAY"), new("DOUBLE STITCH",3,"HELP MAKE",1, Detail: "MORE ARROWS"),
        new("HOT FEET",3,"RUN FASTER",75, Detail: "AFTER DROPS"), new("PATCH EXPERT",3,"FIX 15 MORE",15,2, Detail: "PER KIT"),
        new("FIRESTARTER",3,"OIL REACHES",12,3, Detail: "FARTHER"), new("BROADHEADS",3,"EXTRA SHOT",1, Detail: "PER BUNDLE"),
        new("LONG TOSS",1,"THROW TWICE",2, Detail: "AS FAR"), new("HOT POCKET",1,"CARRY ORE",1, Detail: "5S FOR IRON"),
        new("LUCKY FIND",1,"1 IN 3 HAULS",1, Detail: "DOUBLED"), new("TEAM SPIRIT",1,"NEARBY PALS",1, Detail: "WORK FASTER"),
        new("SPIKED KIT",1,"KITS SPIKE",1,2, Detail: "3 ATTACKERS")
    ];
    public static readonly Upgrade[] Forts =
    [
        new("IRON GATE",5,"GATE HOLDS",60, Detail: "60 MORE HP"), new("DEEP QUIVER",5,"STORE 12",12, Detail: "MORE SHOTS"),
        new("GEARS",5,"ALL SHOPS",32, Detail: "32% FASTER"), new("ORE CHUTE",1,"FREE ORE",1, Detail: "TO FORGE")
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
