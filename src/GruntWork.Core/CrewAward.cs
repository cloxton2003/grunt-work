namespace GruntWork.Core;

public record CrewAward(string Title, string Stat, int Amount)
{
    public static CrewAward For(Worker worker)
    {
        // Compare typical jobs, not raw gate health against individual items.
        // General hauling includes specialist deliveries, so it needs a higher bar.
        (CrewAward Award, double Score)[] candidates =
        [
            (new("TEAM PLAYER", "PASSES", worker.Passes), worker.Passes),
            (new("GATE KEEPER", "HP FIXED", worker.Restored), worker.Restored / 30d),
            (new("FRY COOK", "OIL", worker.Oil), worker.Oil),
            (new("QUIVER KING", "BUNDLES", worker.Volleys), worker.Volleys),
            (new("SHOP BOSS", "BATCHES", worker.Worked), worker.Worked),
            (new("PROSPECTOR", "GATHERED", worker.Gathered), worker.Gathered / 2d),
            (new("HAUL HERO", "DELIVERED", worker.Delivered), worker.Delivered / 3d)
        ];
        var best = candidates.MaxBy(candidate => candidate.Score);
        return best.Score > 0 ? best.Award : new("ON BREAK", "DELIVERED", 0);
    }
}
