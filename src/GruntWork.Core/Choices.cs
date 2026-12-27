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

public sealed partial class Session
{
    public Dictionary<int, Hand> Hands { get; } = [];
    public int ChoiceTicks { get; private set; }
    private int[] ballot = [];
    private static readonly int[] Votes = [2, 5, 8, 11, 14, 17];
    private Hand Personal(Worker worker, Siege world)
    {
        var eligible = Enumerable.Range(0, Catalog.Perks.Length)
            .Where(i => Catalog.Perks[i].Wave <= world.Wave + 1 && worker.Level((Perk)i) < Catalog.Perks[i].Cap
                && (i != (int)Perk.Back || (world.Cheats & (Cheat.UnionRules | Cheat.BottomlessPockets)) == 0)
                && (i != (int)Perk.Lumber && i != (int)Perk.Vein || worker.Level((Perk)i) + 1 < worker.Capacity))
            .ToArray();
        seeds.Shuffle(eligible);
        int general = Array.FindIndex(eligible, i => (Perk)i is Perk.Back or Perk.Boots or Perk.Reach or Perk.Sprint or Perk.Heads);
        if (general > 0) (eligible[0], eligible[general]) = (eligible[general], eligible[0]);
        return new(eligible[..Math.Min(3, eligible.Length)]);
    }

    private void Cards(Siege world)
    {
        Hands.Clear();
        foreach (var worker in world.Crew)
            if (worker.Picks < world.PickTarget) Hands[worker.Seat.Number] = Personal(worker, world);
        ChoiceTicks = 1200;
        Go(Page.Cards);
    }
    private void Vote(Siege world)
    {
        ballot = Enumerable.Range(0, Catalog.Forts.Length)
            .Where(i => world.Improvements[i] < Catalog.Forts[i].Cap &&
                (i != (int)Fortress.Gate || !world.Cheats.HasFlag(Cheat.GlassFortress))).ToArray();
        seeds.Shuffle(ballot);
        ballot = ballot[..Math.Min(3, ballot.Length)];
        Hands.Clear();
        foreach (var w in world.Crew) Hands[w.Seat.Number] = new(ballot);
        ChoiceTicks = 1200;
        Go(Page.Vote);
    }

    public static int Winner(IReadOnlyList<int> votes, int captain, Random random)
    {
        var totals = votes.GroupBy(i => i).ToDictionary(g => g.Key, g => g.Count());
        int most = totals.Values.Max();
        if (totals[captain] == most) return captain;
        var tied = totals.Keys.Where(i => totals[i] == most).ToArray();
        return tied[random.Next(tied.Length)];
    }

    private void Choose(Siege world)
    {
        bool joined = false;
        foreach (var (id, cmd) in Input.Frame)
            if (cmd.A && Team.Find(id) == null && Team.Join(id) is Seat seat)
            {
                world.Add(seat);
                if (Page == Page.Cards) Hands[seat.Number] = Personal(world.Crew[^1], world);
                else Hands[seat.Number] = new(ballot);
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
        if (Page == Page.Cards)
        {
            foreach (var w in world.Crew)
                if (Hands.TryGetValue(w.Seat.Number, out var hand)) w.Skills[hand.Selected]++;
            if (world.NeedsCards) { Cards(world); return; }
            if (Votes.Contains(world.Wave) && ballot.Length == 0) { Vote(world); return; }
        }
        else if (Team.Captain is Seat captain)
        {
            int winner = Winner(Hands.Values.Select(h => h.Selected).ToArray(), Hands[captain.Number].Selected, seeds);
            world.Improvements[winner]++;
            if (winner == (int)Fortress.Gate) world.Health += 60;
            if (world.NeedsCards) { Cards(world); return; }
        }
        ballot = [];
        Hands.Clear();
        world.Next();
        Go(Page.Yard);
    }
}
