namespace GruntWork.Core;

public sealed partial class Siege
{
    private bool suppliedForge, suppliedIron, suppliedLogs;

    private bool TutorialComplete => suppliedForge && suppliedIron && suppliedLogs &&
        Crew.Any(w => w.Volleys > 0) && Crew.Any(w => w.KitsUsed > 0) && Crew.Any(w => w.Oil > 0) &&
        Crew.Any(w => w.StonesLoaded > 0);

    public string? TutorialHint
    {
        get
        {
            if (!Practice || TutorialComplete) return null;
            bool Carrying(Item item) => Crew.Any(w => w.Cargo == item);
            if (Carrying(Item.Arrows)) return "WALK TO EITHER TOWER OR AIM AND PRESS CONFIRM TO THROW";
            if (Crew.All(w => w.Volleys == 0) && Machines[1].Stock[(int)Item.Arrows] > 0)
                return "STOP ON THE ARROWS RIGHT OF THE MIDDLE SHOP TO PICK THEM UP";
            if (!suppliedForge)
                return Carrying(Item.Ore) ? "WALK TO THE FORGE INPUT TO DROP ORE AUTOMATICALLY"
                    : "STOP AT THE ROCKS IN THE BOTTOM RIGHT TO MINE ORE";
            if (!suppliedIron)
                return Carrying(Item.Iron) ? "BRING IRON TO THE LEFT SIDE OF THE MIDDLE SHOP"
                    : "WAIT FOR IRON THEN STOP ON THE LEFT SIDE OF THE FORGE";
            if (!suppliedLogs)
                return Carrying(Item.Log) ? "BRING LOGS TO THE SAME SHOP AS THE IRON"
                    : "STOP AT THE STUMP IN THE BOTTOM LEFT TO CHOP LOGS";
            if (Crew.All(w => w.Volleys == 0)) return "STAND ON THE MIDDLE HAMMER TO MAKE ARROWS FASTER";
            if (Crew.All(w => w.KitsUsed == 0) && NeedsKit)
                return Carrying(Item.Kit) ? "STOP BY A DAMAGED GATE OR WORKSHOP TO USE ONE KIT"
                    : "MAKE A KIT AT THE REPAIR BENCH WITH LOGS AND IRON";
            if (Crew.All(w => w.Oil == 0)) return "BRING TAR AND LOGS TO THE LEFT KETTLE / TAKE OIL TO THE TRAP";
            if (Crew.All(w => w.StonesLoaded == 0)) return "BRING RAW ORE TO THE CATAPULT / IT FIRES AT ARMOUR";
            return null;
        }
    }
}
