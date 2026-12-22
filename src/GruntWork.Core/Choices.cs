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
        Cursor = (Cursor + cmd.Direction + 3) % 3;
        Locked = cmd.A;
    }
}

public sealed partial class Session
{
    public Dictionary<int, Hand> Hands { get; } = [];
    public int ChoiceTicks { get; private set; }
    private int[] ballot = [];
    private static readonly int[] Votes = [2, 5, 8, 11, 14, 17];
    private Hand Personal(Worker worker, int nextWave)
    {
        var eligible = Enumerable.Range(0, Catalog.Perks.Length)
            .Where(i => Catalog.Perks[i].Wave <= nextWave && worker.Level((Perk)i) < Catalog.Perks[i].Cap && (i != (int)Perk.Rally || Team.Members.Count > 1)
                && (i != (int)Perk.Lumber && i != (int)Perk.Vein || worker.Level((Perk)i) + 1 < worker.Capacity))
            .ToArray();
        seeds.Shuffle(eligible);
        int general = Array.FindIndex(eligible, i => (Perk)i is Perk.Back or Perk.Boots or Perk.Reach or Perk.Hands or Perk.Sprint or Perk.Heads);
        if (general > 0) (eligible[0], eligible[general]) = (eligible[general], eligible[0]);
        return new(eligible[..3]);
    }

    private void Cards(Siege world)
    {
        Hands.Clear();
        foreach (var worker in world.Crew)
            if (worker.Picks < world.Wave) Hands[worker.Seat.Number] = Personal(worker, world.Wave + 1);
        ChoiceTicks = 1200;
        Go(Page.Cards);
    }
    private void Vote(Siege world)
    {
        ballot = Enumerable.Range(0, Catalog.Forts.Length)
            .Where(i => world.Improvements[i] < Catalog.Forts[i].Cap).ToArray();
        seeds.Shuffle(ballot);
        Hands.Clear();
        foreach (var w in world.Crew) Hands[w.Seat.Number] = new(ballot[..3]);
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
                if (Page == Page.Cards) Hands[seat.Number] = Personal(world.Crew[^1], world.Wave + 1);
                else Hands[seat.Number] = new(ballot[..3]);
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
            if (world.Crew.Any(w => w.Picks < world.Wave)) { Cards(world); return; }
            if (Votes.Contains(world.Wave) && ballot.Length == 0) { Vote(world); return; }
        }
        else if (Team.Captain is Seat captain)
        {
            int winner = Winner(Hands.Values.Select(h => h.Selected).ToArray(), Hands[captain.Number].Selected, seeds);
            world.Improvements[winner]++;
            if (winner == (int)Fortress.Gate) world.Health += 60;
            if (world.Crew.Any(w => w.Picks < world.Wave)) { Cards(world); return; }
        }
        ballot = [];
        Hands.Clear();
        world.Next();
        Go(Page.Yard);
    }
}
