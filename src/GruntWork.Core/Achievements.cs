namespace GruntWork.Core;

// Values are persistent save identifiers. A medal unlocks its matching modifier.
[Flags]
public enum Cheat
{
    None = 0,
    BigNoggin = 1, LittleGrunts = 2, BigBadGuys = 4, DiscoSiege = 8, Bobbleheads = 16, GiantGoods = 32,
    GruntRush = 64, BottomlessPockets = 128, IndustrialRevolution = 256, UnlimitedAmmo = 512,
    HotPotato = 1024, InvincibleGate = 2048, GoldenTouch = 4096, SuperGrunts = 8192,
    Hounds = 16384, Ogreload = 32768, GlassFortress = 65536, DoubleTrouble = 131072,
    MandatoryOvertime = 262144, UnionRules = 524288
}

public sealed record Achievement(Cheat Reward, string Name, string Goal, string Modifier, string Effect,
    Func<Siege, bool>? Challenge = null, int Wave = 0);

public static class Achievements
{
    public const Cheat Cosmetic = Cheat.BigNoggin | Cheat.LittleGrunts | Cheat.BigBadGuys |
        Cheat.DiscoSiege | Cheat.Bobbleheads | Cheat.GiantGoods;

    public static IReadOnlyList<Achievement> All { get; } =
    [
        new(Cheat.BigNoggin, "FIRST SHIFT", "CLEAR WAVE 1", "BIG NOGGIN", "OVERSIZED GRUNT HEADS", Wave: 1),
        new(Cheat.LittleGrunts, "SHORT STAFFED", "CLEAR A WAVE ALONE", "LITTLE GRUNTS", "HALF-SIZE GRUNTS", s => s.Crew.Count == 1),
        new(Cheat.BigBadGuys, "RAM ROD", "CLEAR WAVE 5", "BIG BAD GUYS", "GIANT ENEMY SPRITES", Wave: 5),
        new(Cheat.DiscoSiege, "NIGHT CREW", "CLEAR A WAVE WITH 3 OR MORE GRUNTS", "DISCO SIEGE", "RAINBOW COATS AND CARGO", s => s.Crew.Count >= 3),
        new(Cheat.Bobbleheads, "HEAD START", "CLEAR WAVE 2", "BOBBLEHEADS", "HEADS WOBBLE AS YOU WORK", Wave: 2),
        new(Cheat.GiantGoods, "HEAVY LIFTING", "GATHER 12 RESOURCES IN ONE RUN", "GIANT GOODS", "OVERSIZED CARGO", s => s.Crew.Sum(w => w.Gathered) >= 12),
        new(Cheat.GruntRush, "ON THE DOUBLE", "CLEAR WAVE 3", "GRUNT RUSH", "RUN TWICE AS FAST", Wave: 3),
        new(Cheat.BottomlessPockets, "FREIGHT TRAIN", "DELIVER 40 ITEMS IN ONE RUN", "BOTTOMLESS POCKETS", "CARRY TEN ITEMS", s => s.Crew.Sum(w => w.Delivered) >= 40),
        new(Cheat.IndustrialRevolution, "SHOP STEWARD", "CLEAR WAVE 8", "INDUSTRIAL REVOLUTION", "INSTANT CRAFTING", Wave: 8),
        new(Cheat.UnlimitedAmmo, "QUARTERMASTER", "LOAD 30 TOWER BUNDLES IN ONE RUN", "UNLIMITED AMMO", "TOWERS NEVER RUN OUT", s => s.Crew.Sum(w => w.Volleys) >= 30),
        new(Cheat.HotPotato, "GOOD CATCH", "PASS CARGO TO A TEAMMATE", "HOT POTATO", "THROW ACROSS THE YARD", s => s.Crew.Any(w => w.Passes > 0)),
        new(Cheat.InvincibleGate, "KINGSLAYER", "WIN THE CAMPAIGN", "INVINCIBLE GATE", "ENEMY HITS CANNOT HURT THE GATE", s => s.Campaign && s.Wave == s.LastWave),
        new(Cheat.GoldenTouch, "GOLD RUSH", "CLEAR WAVE 6", "GOLDEN TOUCH", "DOUBLE HARVESTS UP TO CAPACITY", Wave: 6),
        new(Cheat.SuperGrunts, "FULL BENEFITS", "WIN FULL SIEGE", "SUPER GRUNTS", "ALL PERSONAL PERKS MAXED", s => !s.Campaign && !s.Endless && s.Wave == s.LastWave),
        new(Cheat.Hounds, "OFF THE LEASH", "CLEAR WAVE 4", "OOPS! ALL HOUNDS", "ALL REGULAR ENEMIES ARE HOUNDS", Wave: 4),
        new(Cheat.Ogreload, "TROLL TOLL", "CLEAR WAVE 10", "OGRELOAD", "ALL REGULAR ENEMIES ARE OGRES", Wave: 10),
        new(Cheat.GlassFortress, "NOT A SCRATCH", "CLEAR A WAVE AT FULL GATE HEALTH", "GLASS FORTRESS", "ONE HIT BREAKS THE GATE", s => s.Health >= s.MaxHealth),
        new(Cheat.DoubleTrouble, "SECOND WIND", "CLEAR WAVE 15", "DOUBLE TROUBLE", "TWICE AS MANY ENEMY GROUPS", Wave: 15),
        new(Cheat.MandatoryOvertime, "NO DAYS OFF", "CLEAR ENDLESS WAVE 21", "MANDATORY OVERTIME", "SKIP PREPARATION TIME", s => s.Endless && s.Wave >= 21),
        new(Cheat.UnionRules, "SAFETY FIRST", "USE A REPAIR KIT", "UNION RULES", "CARRY ONLY ONE ITEM", s => s.Crew.Any(w => w.KitsUsed > 0))
    ];

    public static readonly Cheat Known = All.Aggregate(Cheat.None, (flags, entry) => flags | entry.Reward);
    public static int Rows => (All.Count + 1) / 2;

    public static bool IsEarned(Preferences settings, Achievement entry) =>
        settings.Medals.HasFlag(entry.Reward) || entry.Wave > 0 && settings.Best >= entry.Wave;

    public static Cheat Toggle(Cheat active, Cheat reward)
    {
        Cheat conflict = reward switch
        {
            Cheat.Hounds or Cheat.Ogreload => Cheat.Hounds | Cheat.Ogreload,
            Cheat.GlassFortress or Cheat.InvincibleGate => Cheat.GlassFortress | Cheat.InvincibleGate,
            Cheat.BottomlessPockets or Cheat.UnionRules => Cheat.BottomlessPockets | Cheat.UnionRules,
            _ => Cheat.None
        };
        return active.HasFlag(reward) ? active & ~reward : (active & ~conflict) | reward;
    }
}

public sealed partial class Session
{
    public Cheat ActiveCheats { get; private set; }
    public Cheat Earned { get; private set; }
    public bool Preview { get; } = preview;
    public bool Ranked => !Preview && ActiveCheats == Cheat.None;
    public bool CanEarnRewards => !Preview && (ActiveCheats & ~Achievements.Cosmetic) == 0;
    public bool Unlocked(Achievement entry) => Preview || Achievements.IsEarned(Settings, entry);

    private void BrowseAchievements(Command lead)
    {
        if (lead.B) { Go(Page.Title); return; }
        Cursor = Wrap(Cursor + lead.Y, Achievements.All.Count);
        if (lead.X != 0)
        {
            int rows = Achievements.Rows;
            int other = Cursor < rows ? Cursor + rows : Cursor - rows;
            Cursor = Math.Min(other, Achievements.All.Count - 1);
        }
        var entry = Achievements.All[Cursor];
        if (lead.A && Unlocked(entry)) ActiveCheats = Achievements.Toggle(ActiveCheats, entry.Reward);
        if (lead.Start) ActiveCheats = Cheat.None;
    }

    private void RecordClear(Siege world)
    {
        Earned = Cheat.None;
        RewardWave = 0;
        if (!CanEarnRewards) return;
        foreach (var entry in Achievements.All)
        {
            if (Unlocked(entry)) continue;
            if (entry.Challenge?.Invoke(world) ?? world.Wave >= entry.Wave)
                Earned |= entry.Reward;
        }
        Settings.Medals |= Earned;
        if (Settings.Reward(Math.Min(world.Wave, Catalog.Waves.Length))) RewardWave = world.Wave;
        Dirty |= Earned != Cheat.None || RewardWave != 0;
    }
}
