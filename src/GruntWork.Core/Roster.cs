namespace GruntWork.Core;

public enum Talent { Steady, Cute, Speedy, Hauler, Smith, Medic, Scout, Logger, Miner, Chef,
    Fletcher, Sprinter, Sniper, Foreman, Porter, Furnace, Lucky, Coach, Trapper, Royal,
    Courier, Mason, Ranger, Woodcutter, Prospector, Armorer, Brewer, Archer, Captain, Guardian }

public sealed record Recruit(Talent Talent, string Name, int Wave, Outfit Look, string Benefit, string Quirk,
    Perk? Specialty = null, float Pace = 1);

public static class Roster
{
    public const int Columns = 10;
    public static readonly Recruit[] All =
    [
        new(Talent.Steady, "GRUNT", 0, new(0,0,0,0), "STEADY HANDS", "NO QUIRKS"),
        new(Talent.Cute, "PIP", 0, new(2,3,4,0), "CUTE / FREE GIFT", "EVERY 15 SEC"),
        new(Talent.Speedy, "ZIP", 0, new(4,2,3,1), "18% FASTER", "MAY STUMBLE", Pace: 1.18f),
        new(Talent.Hauler, "BRICK", 0, new(1,1,2,1), "CARRY +1", "8% SLOWER", Perk.Back, .92f),
        new(Talent.Smith, "CINDER", 1, new(3,1,1,3), "FORGE +200%", "5% SLOWER", Perk.Bellows, .95f),
        new(Talent.Medic, "DOC", 1, new(5,0,5,2), "REPAIR +15", "KIT EXPERT", Perk.Patch),
        new(Talent.Scout, "REED", 2, new(2,2,3,0), "REACH +15", "LONG ARMS", Perk.Reach),
        new(Talent.Logger, "STUMP", 2, new(0,4,2,1), "LOG +1", "5% SLOWER", Perk.Lumber, .95f),
        new(Talent.Miner, "FLINT", 3, new(4,5,1,3), "ORE +1", "5% SLOWER", Perk.Vein, .95f),
        new(Talent.Chef, "SIZZLE", 3, new(3,4,0,0), "OIL RANGE +12", "HOT STUFF", Perk.Fire),
        new(Talent.Fletcher, "QUILL", 4, new(5,2,4,2), "ARROW YIELD +1", "WORK THE RACK", Perk.Stitch),
        new(Talent.Sprinter, "SKIP", 4, new(1,5,3,2), "EXTRA SPRINT", "AFTER DELIVERY", Perk.Sprint),
        new(Talent.Sniper, "BARB", 5, new(0,6,1,1), "PIERCE +1", "LOAD A TOWER", Perk.Heads),
        new(Talent.Foreman, "BOSS", 5, new(2,4,5,3), "WORK +85%", "BUSY HANDS", Perk.Hands),
        new(Talent.Porter, "LOB", 6, new(4,6,0,0), "DOUBLE THROW", "PASS RANGE", Perk.Toss),
        new(Talent.Furnace, "COAL", 8, new(3,1,2,2), "SMELT IN HAND", "HOLD ORE 5 SEC", Perk.Smelt),
        new(Talent.Lucky, "DICE", 10, new(5,7,4,1), "DOUBLE HARVEST", "1 IN 3 CHANCE", Perk.Luck),
        new(Talent.Coach, "CHIEF", 12, new(1,6,5,2), "ALLY WORK +50%", "STAND NEARBY", Perk.Rally),
        new(Talent.Trapper, "SPIKE", 15, new(4,7,2,2), "THORNS ON FIX", "HURT ATTACKERS", Perk.Thorns),
        new(Talent.Royal, "DUKE", 20, new(0,7,3,3), "FREE ARROWS", "EVERY 15 SEC"),
        new(Talent.Courier, "DASH", 1, new(1,0,5,1), "CARRY +1", "4% SLOWER", Perk.Back, .96f),
        new(Talent.Mason, "MORTAR", 2, new(3,0,2,3), "REPAIR +15", "6% FASTER", Perk.Patch, 1.06f),
        new(Talent.Ranger, "FERN", 3, new(0,1,3,0), "REACH +15", "5% FASTER", Perk.Reach, 1.05f),
        new(Talent.Woodcutter, "ASH", 4, new(5,2,1,3), "LOG +1", "3% SLOWER", Perk.Lumber, .97f),
        new(Talent.Prospector, "SLATE", 5, new(1,3,0,1), "ORE +1", "3% SLOWER", Perk.Vein, .97f),
        new(Talent.Armorer, "ANVIL", 6, new(4,3,4,2), "FORGE +200%", "2% SLOWER", Perk.Bellows, .98f),
        new(Talent.Brewer, "FIZZ", 7, new(2,3,1,3), "OIL RANGE +12", "6% FASTER", Perk.Fire, 1.06f),
        new(Talent.Archer, "BOW", 9, new(3,4,0,2), "PIERCE +1", "4% FASTER", Perk.Heads, 1.04f),
        new(Talent.Captain, "ROAR", 13, new(0,5,5,0), "ALLY WORK +50%", "5% FASTER", Perk.Rally, 1.05f),
        new(Talent.Guardian, "BASALT", 18, new(5,5,3,1), "THORNS ON FIX", "5% FASTER", Perk.Thorns, 1.05f)
    ];

    public static IEnumerable<Recruit> Unlocks(int wave) => All.Where(r => r.Wave == wave && wave > 0);
}
