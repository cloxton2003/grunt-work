namespace GruntWork.Core;

public enum Talent { Steady, Cute, Speedy, Hauler, Smith, Medic, Scout, Logger, Miner, Chef,
    Fletcher, Sprinter, Sniper, Foreman, Porter, Furnace, Lucky, Coach, Trapper, Royal,
    Courier, Mason, Ranger, Woodcutter, Prospector, Armorer, Brewer, Archer, Captain, Guardian }

public sealed record Recruit(Talent Talent, string Name, int Wave, Outfit Look, Perk? Specialty = null, float Pace = 1)
{
    public const int CoalSeconds = 5;
    public bool IsUnlocked(int bestWave) => bestWave >= Wave;

    public Trade? Affinity => Specialty is Perk id ? Catalog.Get(id).Trade : Talent switch
    {
        Talent.Furnace => Trade.Blacksmith,
        Talent.Lucky => Trade.Lumberjack,
        Talent.Porter or Talent.Captain or Talent.Speedy => Trade.Runner,
        Talent.Trapper or Talent.Guardian => Trade.Defender,
        _ => null
    };

    public string Benefit => Specialty is Perk id ? Catalog.Get(id).Benefit : Talent switch
    {
        Talent.Cute => "FREE GOODS / 15S",
        Talent.Royal => "FREE ARROWS / 15S",
        Talent.Speedy => "18% FASTER",
        Talent.Porter or Talent.Captain => "+50% THROW RANGE",
        Talent.Furnace => $"ORE TO IRON IN {CoalSeconds}S",
        Talent.Lucky => "1 IN 6 DOUBLE",
        Talent.Trapper or Talent.Guardian => "2 SPIKES PER KIT",
        _ => "STEADY HANDS"
    };

    public string Detail => Specialty is Perk id ? Catalog.Get(id).Detail : Talent switch
    {
        Talent.Cute => "Every 15 seconds, add a random log, ore, iron or arrow bundle to the crew reserve.",
        Talent.Royal => "Every 15 seconds, add a free arrow bundle to the crew reserve. Collect it at the rack.",
        Talent.Speedy => "Run 18% faster. Every 6 seconds of running you have a 1 in 3 chance to stumble briefly.",
        Talent.Porter or Talent.Captain => "Throw 50% farther to allies and bins. Long Toss replaces this with double range.",
        Talent.Furnace => $"Carry ore for {CoalSeconds} seconds. The whole stack turns into iron as you walk. Skip the forge.",
        Talent.Lucky => "One in six harvests doubles your haul up to capacity. Lucky Find improves the odds and saves overflow.",
        Talent.Trapper or Talent.Guardian => "Gate repairs add 2 spikes. Each hits back for 5 damage. Spiked Kit replaces this benefit.",
        _ => "Carry supplies, load the archers and fix the gate. Pick your first skill when you level up."
    };

    public string Quirk => Talent == Talent.Speedy ? "MAY STUMBLE" : Pace != 1
        ? $"{Math.Abs((int)Math.Round((Pace - 1) * 100))}% " + (Pace < 1 ? "SLOWER" : "FASTER")
        : Specialty is Perk perk ? Catalog.Get(perk).Name : "NO PENALTY";
}

public static class Roster
{
    public const int Columns = 10;
    public static readonly Recruit[] All =
    [
        new(Talent.Steady, "GRUNT", 0, new(0,0,0,0)),
        new(Talent.Cute, "PIP", 0, new(2,3,4,0)),
        new(Talent.Speedy, "ZIP", 0, new(4,2,3,1), Pace: 1.18f),
        new(Talent.Hauler, "BRICK", 0, new(1,1,2,1), Perk.Back, .92f),
        new(Talent.Smith, "CINDER", 1, new(3,1,1,3), Perk.Vein, .95f),
        new(Talent.Medic, "DOC", 1, new(5,0,5,2), Perk.Patch),
        new(Talent.Scout, "REED", 2, new(2,2,3,0), Perk.Reach),
        new(Talent.Logger, "STUMP", 2, new(0,4,2,1), Perk.Lumber, .95f),
        new(Talent.Miner, "FLINT", 3, new(4,5,1,3), Perk.Vein, .95f),
        new(Talent.Chef, "SIZZLE", 3, new(3,4,0,0), Perk.Fire),
        new(Talent.Fletcher, "QUILL", 4, new(5,2,4,2), Perk.Heads),
        new(Talent.Sprinter, "SKIP", 4, new(1,5,3,2), Perk.Sprint),
        new(Talent.Sniper, "BARB", 5, new(0,6,1,1), Perk.Heads),
        new(Talent.Foreman, "BOSS", 5, new(2,4,5,3), Perk.Back),
        new(Talent.Porter, "LOB", 6, new(4,6,0,0)),
        new(Talent.Furnace, "COAL", 8, new(3,1,2,2)),
        new(Talent.Lucky, "DICE", 10, new(5,7,4,1)),
        new(Talent.Coach, "CHIEF", 12, new(1,6,5,2), Perk.Motivator),
        new(Talent.Trapper, "SPIKE", 15, new(4,7,2,2)),
        new(Talent.Royal, "DUKE", 20, new(0,7,3,3)),
        new(Talent.Courier, "DASH", 1, new(1,0,5,1), Perk.Back, .96f),
        new(Talent.Mason, "MORTAR", 2, new(3,0,2,3), Perk.Patch, 1.06f),
        new(Talent.Ranger, "FERN", 3, new(0,1,3,0), Perk.Reach, 1.05f),
        new(Talent.Woodcutter, "ASH", 4, new(5,2,1,3), Perk.Lumber, .97f),
        new(Talent.Prospector, "SLATE", 5, new(1,3,0,1), Perk.Vein, .97f),
        new(Talent.Armorer, "ANVIL", 6, new(4,3,4,2), Perk.Vein, .98f),
        new(Talent.Brewer, "FIZZ", 7, new(2,3,1,3), Perk.Fire, 1.06f),
        new(Talent.Archer, "BOW", 9, new(3,4,0,2), Perk.Heads, 1.04f),
        new(Talent.Captain, "ROAR", 13, new(0,5,5,0), null, 1.05f),
        new(Talent.Guardian, "BASALT", 18, new(5,5,3,1), null, 1.05f)
    ];

    public static IEnumerable<Recruit> Unlocks(int wave) => All.Where(r => r.Wave == wave && wave > 0);
}
