namespace GruntWork.Core;

public enum Trade { Runner, Blacksmith, Lumberjack, Quartermaster, Defender, Foreman }
public enum Tier { Trade, Mastery, Veteran, Evolution, Legendary, Fortress, Supply }
public enum Perk
{
    Back, Boots, Lumber, Vein, Reach, Sprint, Patch, Fire, Heads, Toss, Smelt, Luck, Thorns,
    Light, Pickaxe, Bellows, Grip, Axe, Timber, Resourceful, Busy, Stocked, Stitch, Bag,
    Reinforced, Help, Relay, Motivator, Wind, Chief,
    Heavy, Fleet, Efficient, Craftsman, Sharp, Tools, Pyro, Experienced,
    Cannon, Furnace, Mother, Warehouse, Fortress, Warlord,
    Chain, Echo, Phoenix,
    Gate, Storage, Bows, Reservoir, Supplies, Spikes, Archers, Parts,
    Volley, Plating, Oil, Blitz
}

public sealed record Upgrade(Perk Id, string Name, Trade? Trade, int Step, string Summary, string Explanation,
    Tier Tier = Tier.Trade, int Cap = 1, int Wave = 1)
{
    public string Benefit => string.Format(Summary, Step);
    public string Detail => string.Format(Explanation, Step);
    public bool Special => Tier is Tier.Mastery or Tier.Evolution or Tier.Legendary;
}

public static partial class Catalog
{
    public const int MasteryLimit = 2;
    public const int TradeSize = 4;
    public static readonly Trade[] Trades = Enum.GetValues<Trade>();
    public static readonly Upgrade[] Perks = BuildPerks();
    public static Upgrade Get(Perk id) => Perks[(int)id];
    public static Upgrade Mastery(Trade trade) => Perks.Single(p => p.Trade == trade && p.Tier == Tier.Mastery);

    private static Upgrade[] BuildPerks()
    {
        Upgrade[] cards =
        [
            new(Perk.Boots, "QUICK BOOTS", Trade.Runner, 15, "+{0}% SPEED", "Run {0}% faster, with or without cargo."),
            new(Perk.Reach, "LONG REACH", Trade.Runner, 20, "+{0} REACH", "Deliver from {0} units farther away. Pickup range stays the same."),
            new(Perk.Sprint, "HOT FEET", Trade.Runner, 2, "{0}S SPRINT", "Sprint 38% faster for {0} seconds after each delivery, even partial loads."),
            new(Perk.Light, "LIGHT LOAD", Trade.Runner, 25, "+{0}% EMPTY", "Run {0}% faster when carrying no cargo. Get back to the next pickup sooner."),
            new(Perk.Toss, "LONG TOSS", Trade.Runner, 2, "DOUBLE RANGE", "Throw twice as far to grunts or bins. A successful pass also starts your sprint.", Tier.Mastery),

            new(Perk.Vein, "DEEP VEIN", Trade.Blacksmith, 1, "+{0} ORE", "Mine {0} extra ore per swing, up to your carrying limit."),
            new(Perk.Pickaxe, "PICKAXE", Trade.Blacksmith, 40, "+{0}% MINING", "Swing your pick {0}% faster at the mine."),
            new(Perk.Bellows, "BELLOWS", Trade.Blacksmith, 50, "+{0}% FORGE", "Ore you deliver smelts {0}% faster in the forge. No need to stay nearby."),
            new(Perk.Grip, "IRON GRIP", Trade.Blacksmith, 2, "+{0} METAL", "Carry {0} more ore or iron per trip. Other loads are unaffected."),
            new(Perk.Smelt, "HOT POCKET", Trade.Blacksmith, 3, "IRON IN {0}S", "Carry ore for {0} seconds to turn the entire stack into iron. Keep moving and skip the forge.", Tier.Mastery),

            new(Perk.Lumber, "LUMBERJACK", Trade.Lumberjack, 1, "+{0} LOG", "Chop {0} extra log per swing. Cut through fallen trees faster on the road."),
            new(Perk.Axe, "SHARP AXE", Trade.Lumberjack, 40, "+{0}% CHOP", "Chop {0}% faster at the wood pile."),
            new(Perk.Timber, "TIMBER ARMS", Trade.Lumberjack, 2, "+{0} LOG SLOTS", "Carry {0} more logs per trip. Other loads are unaffected."),
            new(Perk.Resourceful, "RESOURCEFUL", Trade.Lumberjack, 25, "+{0}% ORE / TAR", "Gather ore and tar {0}% faster. Stacks with Pickaxe."),
            new(Perk.Luck, "LUCKY FIND", Trade.Lumberjack, 3, "1 IN {0} DOUBLE", "One in {0} harvests doubles your haul. Extra goods wait at the source if your hands are full.", Tier.Mastery),

            new(Perk.Back, "STRONG BACK", Trade.Quartermaster, 1, "+{0} SLOT", "Carry {0} extra item of any kind. Stacks with specialist slots."),
            new(Perk.Busy, "BUSY HANDS", Trade.Quartermaster, 25, "+{0}% CRAFT", "A batch using your ingredients runs {0}% faster. Applies once per batch."),
            new(Perk.Stocked, "WELL STOCKED", Trade.Quartermaster, 2, "DOUBLE PICKUP", "Pick up finished goods from workshop pallets twice as fast."),
            new(Perk.Stitch, "DOUBLE STITCH", Trade.Quartermaster, 3, "3RD BATCH +1", "Every third arrow batch you supply makes an extra bundle, even if you only supplied one ingredient."),
            new(Perk.Bag, "BOTTOMLESS BAG", Trade.Quartermaster, 2, "+{0} / INSTANT", "Carry {0} more items of any kind. Stop at an output pallet to pick up goods instantly.", Tier.Mastery),

            new(Perk.Patch, "PATCH EXPERT", Trade.Defender, 15, "+{0} REPAIR", "Restore {0} more HP per kit on a damaged gate or wagon. Does not affect rebuilding.", Wave: 2),
            new(Perk.Heads, "BROADHEADS", Trade.Defender, 1, "+1-3 SHOTS", "Add 1 shot per bundle to the next volley. Gain another at 2 and 4 Defender skills. These shots ignore shields."),
            new(Perk.Fire, "FIRESTARTER", Trade.Defender, 1, "+{0} BURN", "Oil you load reaches farther down the road and deals one extra pulse of damage.", Wave: 3),
            new(Perk.Reinforced, "REINFORCED", Trade.Defender, 5, "{0}S GUARD", "Repair the gate to halve incoming gate damage for {0} seconds.", Wave: 2),
            new(Perk.Thorns, "SPIKED KIT", Trade.Defender, 6, "{0} SPIKES", "Gate repairs add {0} spikes, up to 9. Each attack consumes one and deals 5 damage back.", Tier.Mastery, Wave: 2),

            new(Perk.Help, "HELPING HAND", Trade.Foreman, 25, "+{0}% GATHER", "Nearby teammates gather {0}% faster. Playing alone? The bonus applies to you."),
            new(Perk.Relay, "RELAY", Trade.Foreman, 2, "PASS SPRINT", "Pass cargo to give both grunts a {0} second sprint. Alone, throw to a bin instead."),
            new(Perk.Motivator, "MOTIVATOR", Trade.Foreman, 2, "2X DRUMS", "Charge the rally drum twice as fast. Stand still by the band for one second."),
            new(Perk.Wind, "SECOND WIND", Trade.Foreman, 20, "+{0}% RESCUE", "Below 40% gate health, nearby allies run {0}% faster. In solo play you get the boost."),
            new(Perk.Chief, "WAR CHIEF", Trade.Foreman, 25, "CREW RALLY", "Lead a rally for an extra {0}% crew movement and gathering speed, including encores.", Tier.Mastery),

            new(Perk.Heavy, "HEAVY LIFTER", null, 1, "+{0} SLOT", "Carry one more item of any kind.", Tier.Veteran, 3),
            new(Perk.Fleet, "FLEET FOOTED", null, 3, "+{0}% RUN", "Increase your base running speed by {0}%.", Tier.Veteran, 8),
            new(Perk.Efficient, "EFFICIENT", null, 5, "+{0}% GATHER", "Gather all raw materials {0}% faster.", Tier.Veteran, 10),
            new(Perk.Craftsman, "CRAFTSMAN", null, 5, "+{0}% CRAFT", "Batches you supply run {0}% faster. Only the highest supplier bonus applies.", Tier.Veteran, 10),
            new(Perk.Sharp, "SHARPSHOOTER", null, 5, "+{0}% VOLLEY", "Your bundles boost the next volley damage by {0}%. Highest bonus wins.", Tier.Veteran, 10),
            new(Perk.Tools, "TOOL KIT", null, 5, "+{0} REPAIR", "Your repair kits restore {0} more gate HP.", Tier.Veteran, 8, 2),
            new(Perk.Pyro, "PYROMANIAC", null, 1, "+{0} BURN", "Oil you deliver burns for one extra pulse and gains range up to 3 ranks.", Tier.Veteran, 5, 3),
            new(Perk.Experienced, "LONG STRIDE", null, 5, "+{0}% SPRINT", "Your delivery sprints last {0}% longer.", Tier.Veteran, 10),

            new(Perk.Cannon, "CANNON ARM", Trade.Runner, 1400, "YARD RANGE", "Throw to a teammate or bin anywhere in the courtyard.", Tier.Evolution),
            new(Perk.Furnace, "LIVING FURNACE", Trade.Blacksmith, 1, "INSTANT IRON", "Ore turns to iron immediately. Mine at the top of the pile to keep raw ore for the catapult.", Tier.Evolution),
            new(Perk.Mother, "MOTHER LODE", Trade.Lumberjack, 3, "3RD HAUL X2", "Every third harvest is guaranteed to double. Other harvests still roll Lucky Find.", Tier.Evolution),
            new(Perk.Warehouse, "WAREHOUSE", Trade.Quartermaster, 3, "+{0} SLOTS", "Carry {0} more goods. Your instant pickup takes as much of the batch as fits.", Tier.Evolution),
            new(Perk.Fortress, "IRON FORTRESS", Trade.Defender, 15, "+{0} ARMOR", "Your gate repairs grant {0} bonus armor until the next wave. Stack up to 60.", Tier.Evolution),
            new(Perk.Warlord, "WARLORD", Trade.Foreman, 2, "+{0} CREW SLOTS", "Your rally gives the crew {0} extra slots and another 10% speed. Carried goods survive expiry.", Tier.Evolution),

            new(Perk.Chain, "CHAIN FIRE", null, 1, "BOTH TOWERS", "Each arrow bundle you deliver also charges the opposite tower without spending another bundle.", Tier.Legendary),
            new(Perk.Echo, "ECHO FORGE", null, 1, "DOUBLE IRON", "Double iron from ore you deliver to the forge or smelt by hand. Extra iron waits at the pallet.", Tier.Legendary),
            new(Perk.Phoenix, "PHOENIX", null, 25, "LAST STAND", "Once per wave, prevent a fatal gate hit and restore {0}% gate health. One rescue per owner.", Tier.Legendary),

            new(Perk.Blitz, "NIGHT SHIFT", null, 1, "2X WORK", "For the entire next wave all workshops run at double speed. Multiple picks bank extra waves.", Tier.Legendary, int.MaxValue),

            new(Perk.Gate, "STONE WALLS", null, 25, "+{0} GATE HP", "Increase maximum and current gate HP by {0}.", Tier.Fortress, 12),
            new(Perk.Storage, "BIG BINS", null, 2, "+{0} STORAGE", "Every workshop input and output holds {0} more items.", Tier.Fortress, 6),
            new(Perk.Bows, "QUICK BOWS", null, 5, "+{0}% FIRE RATE", "Both towers fire ordinary shots {0}% faster.", Tier.Fortress, 10),
            new(Perk.Reservoir, "RESERVOIR", null, 1, "+{0} OIL SLOT", "The gatehouse stores another oil charge.", Tier.Fortress, 5, 3),
            new(Perk.Supplies, "SUPPLY DROP", null, 1, "+{0} BUNDLE", "Start each wave with an extra arrow bundle in reserve.", Tier.Fortress, 3),
            new(Perk.Spikes, "BARBED GATE", null, 2, "+{0} SPIKES", "Start each wave with {0} more spikes, up to 9 total.", Tier.Fortress, 4),
            new(Perk.Archers, "KEEN EYES", null, 5, "+{0}% DAMAGE", "Ordinary shots from both towers deal {0}% more damage.", Tier.Fortress, 10),
            new(Perk.Parts, "SPARE PARTS", null, 1, "AUTO REPAIR", "Restore one damaged building between waves, towers first.", Tier.Fortress, 6),

            new(Perk.Volley, "RELOAD", null, 6, "+{0} AMMO", "Add {0} shots to both towers. Each full tower sends a spare bundle to the rack instead.", Tier.Supply, int.MaxValue),
            new(Perk.Plating, "FIELD PLATE", null, 15, "+{0} ARMOR", "Add {0} temporary gate armor for the next wave.", Tier.Supply, int.MaxValue),
            new(Perk.Oil, "FIRE BOMB", null, 1, "+{0} OIL", "Add one oil flask to the pickup reserve for the next wave.", Tier.Supply, int.MaxValue, 3)
        ];
        return cards.OrderBy(card => card.Id).ToArray();
    }
}
