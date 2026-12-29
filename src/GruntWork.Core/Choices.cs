namespace GruntWork.Core;

public sealed class Hand(int[] options)
{
    public int[] Options { get; } = options;
    public int Cursor;
    public int Selected => Options[Cursor];
    public bool Locked;
    public void Choose(Command cmd)
    {
        if (Locked) return;
        Cursor = (Cursor + cmd.Direction + Options.Length) % Options.Length;
        Locked = cmd.A;
    }
}

public sealed partial class Siege
{
    public bool NeedsCards => Crew.Any(CanPick);

    // A large haul can reach a perk cap before the next wave unlocks more options.
    internal bool CanPick(Worker worker) => worker.Picks < PickTarget && !Cheats.HasFlag(Cheat.SuperGrunts)
        && EligiblePerks(worker).Any();

    internal IEnumerable<int> EligiblePerks(Worker worker) =>
        Enumerable.Range(0, Catalog.Perks.Length)
            .Where(i => Catalog.Perks[i].Wave <= Wave + 1 && worker.Level((Perk)i) < Catalog.Perks[i].Cap
                && (i != (int)Perk.Back || (Cheats & (Cheat.UnionRules | Cheat.BottomlessPockets)) == 0)
                && (i != (int)Perk.Lumber && i != (int)Perk.Vein || worker.Level((Perk)i) + 1 < worker.Capacity));
}

public sealed partial class Session
{
    public Dictionary<int, Hand> Hands { get; } = [];
    public int ChoiceTicks { get; private set; }
    private Hand Personal(Worker worker, Siege world)
    {
        var eligible = world.EligiblePerks(worker).ToArray();
        seeds.Shuffle(eligible);
        int general = Array.FindIndex(eligible, i => (Perk)i is Perk.Back or Perk.Boots or Perk.Reach or Perk.Sprint or Perk.Heads);
        if (general > 0) (eligible[0], eligible[general]) = (eligible[general], eligible[0]);
        return new(eligible[..Math.Min(3, eligible.Length)]);
    }

    private void Cards(Siege world)
    {
        Hands.Clear();
        foreach (var worker in world.Crew)
            if (world.CanPick(worker)) Hands[worker.Seat.Number] = Personal(worker, world);
        ChoiceTicks = 1200;
        Go(Page.Cards);
    }

    private void Choose(Siege world)
    {
        bool joined = false;
        foreach (var (id, cmd) in Input.Frame)
            if (cmd.A && Team.Find(id) == null && Team.Join(id) is Seat seat)
            {
                world.Add(seat);
                Hands[seat.Number] = Personal(world.Crew[^1], world);
                joined = true;
            }
        if (joined)
        {
            ChoiceTicks = 1200;
            Input.Guard();
            return;
        }
        foreach (var seat in Team.Members)
            if (Hands.TryGetValue(seat.Number, out var hand)) hand.Choose(For(seat));
        if (--ChoiceTicks > 0 && Hands.Values.Any(h => !h.Locked)) return;
        foreach (var w in world.Crew)
            if (Hands.TryGetValue(w.Seat.Number, out var hand)) w.Skills[hand.Selected]++;
        if (world.NeedsCards) { Cards(world); return; }
        Hands.Clear();
        world.Next();
        Go(Page.Yard);
    }
}
