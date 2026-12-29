using GruntWork.Core;
using static GruntWork.Game.RecruitIcon;

namespace GruntWork.Game;

internal enum RecruitIcon
{
    Pack, Fist, Boot, Pickaxe, Hatchet, Hammer, Drum, Shield, Cart, Bin, Ore, Iron,
    Arrows, Log, Oil, Fire, Spikes, Warning, Throw
}

internal readonly record struct RecruitHint(RecruitIcon Icon, string Text);

// The badge describes a job, not a restriction on which skills the player can learn.
internal readonly record struct RecruitGuide(RecruitHint Role, RecruitHint First, RecruitHint Second)
{
    public static RecruitGuide For(Recruit recruit)
    {
        var (first, second) = recruit.Specialty is Perk id ? Skill(Catalog.Get(id)) : TalentHints(recruit);
        // Keep the trade-off visible even when there is more to say about the skill on LB.
        if (recruit.Pace != 1 && recruit.Talent != Talent.Speedy) second = Speed(recruit);
        return new(Job(recruit), first, second);
    }

    private static RecruitHint Job(Recruit recruit) => recruit.Talent switch
    {
        Talent.Steady => new(Fist, "All-rounder"),
        Talent.Cute or Talent.Royal => new(Cart, "Supplier"),
        Talent.Medic or Talent.Mason => new(Hammer, "Engineer"),
        _ => recruit.Affinity switch
        {
            Trade.Runner => new(Boot, nameof(Trade.Runner)),
            Trade.Blacksmith => new(Pickaxe, nameof(Trade.Blacksmith)),
            Trade.Lumberjack => new(Hatchet, nameof(Trade.Lumberjack)),
            Trade.Quartermaster => new(Pack, nameof(Trade.Quartermaster)),
            Trade.Defender => new(Shield, nameof(Trade.Defender)),
            Trade.Foreman => new(Fist, nameof(Trade.Foreman)),
            _ => throw new ArgumentOutOfRangeException(nameof(recruit))
        }
    };

    private static RecruitHint Speed(Recruit recruit)
    {
        int percent = (int)Math.Round(Math.Abs(recruit.Pace - 1) * 100);
        return new(Boot, $"Run {percent}% " + (recruit.Pace < 1 ? "slower" : "faster"));
    }

    private static (RecruitHint, RecruitHint) Skill(Upgrade skill) => skill.Id switch
    {
        Perk.Back => (new(Pack, $"Carry {skill.Step} extra item"), new(Cart, "Works for any cargo")),
        Perk.Vein => (new(Ore, $"+{skill.Step} ore per swing"), new(Pickaxe, "Fill your pack faster")),
        Perk.Lumber => (new(Log, $"+{skill.Step} log per swing"), new(Hatchet, "Clear trees faster")),
        Perk.Reach => (new(Fist, "Drop off from afar"), new(Bin, "At bins and towers")),
        Perk.Patch => (new(Hammer, $"+{skill.Step} HP per repair kit"), new(Cart, "Fix gates and carts")),
        Perk.Fire => (new(Oil, "Oil reaches farther"), new(Fire, "One extra burn")),
        Perk.Heads => (new(Arrows, "+1-3 arrow shots"), new(Shield, "Pierce shields")),
        Perk.Sprint => (new(Boot, $"Sprint for {skill.Step} seconds"), new(Bin, "After each delivery")),
        Perk.Motivator => (new(Drum, "Rally twice as fast"), new(Boot, "Speed up the crew")),
        _ => throw new ArgumentOutOfRangeException(nameof(skill))
    };

    private static (RecruitHint, RecruitHint) TalentHints(Recruit recruit) => recruit.Talent switch
    {
        Talent.Steady => (new(Arrows, "Supply the archers"), new(Hammer, "Repair the gate")),
        Talent.Cute => (new(Pack, "Free item every 15s"), new(Bin, "For the whole crew")),
        Talent.Royal => (new(Arrows, "Free arrows (15s)"), new(Bin, "Pick up at the rack")),
        Talent.Speedy => (Speed(recruit), new(Warning, "Might trip")),
        Talent.Porter or Talent.Captain => (new(Throw, "Throw 50% farther"), new(Bin, "To friends or bins")),
        Talent.Furnace => (new(Ore, $"Carry ore for {Recruit.CoalSeconds}s"), new(Iron, "It turns into iron")),
        Talent.Lucky => (new(Pack, "Double your haul"), new(Log, "1 in 6 harvests")),
        Talent.Trapper or Talent.Guardian => (new(Spikes, "Add 2 gate spikes"), new(Hammer, "With each repair")),
        _ => throw new ArgumentOutOfRangeException(nameof(recruit))
    };
}
