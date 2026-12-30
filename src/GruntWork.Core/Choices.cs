namespace GruntWork.Core;

public sealed class Hand(int[] options)
{
    public int[] Options { get; } = options;
    public int Cursor;
    public int Selected => Options[Cursor];
    public bool Locked;
    public bool Inspecting { get; private set; }
    public void Choose(Command cmd)
    {
        if (Locked) return;
        if (cmd.Info || cmd.Customize) Inspecting = !Inspecting;
        if (cmd.B) Inspecting = false;
        Cursor = (Cursor + cmd.Direction + Options.Length) % Options.Length;
        Locked = cmd.A;
    }
}

public sealed partial class Siege
{
    public bool NeedsCards => Crew.Any(CanPick);

    internal bool CanPick(Worker worker) => worker.Picks < PickTarget && !Cheats.HasFlag(Cheat.SuperGrunts)
        && EligiblePerks(worker).Any();

    internal bool Relevant(Upgrade card)
    {
        if (card.Wave > Wave + 1) return false;
        if ((Cheats & (Cheat.UnionRules | Cheat.BottomlessPockets)) != 0 &&
            card.Id is Perk.Back or Perk.Grip or Perk.Timber or Perk.Heavy or Perk.Warehouse) return false;
        if (Cheats.HasFlag(Cheat.UnionRules) && card.Id is Perk.Lumber or Perk.Vein) return false;
        if (Cheats.HasFlag(Cheat.HotPotato) && card.Id == Perk.Cannon) return false;
        if (Cheats.HasFlag(Cheat.GlassFortress) && card.Id is Perk.Gate or Perk.Phoenix or Perk.Plating or Perk.Fortress) return false;
        return true;
    }

    internal IEnumerable<Upgrade> EligiblePerks(Worker worker)
    {
        bool overtime = Endless && worker.NextLevel > LastWave;
        bool milestone = overtime && worker.NextLevel % 5 == 0;
        bool canMaster = worker.Masteries < Catalog.MasteryLimit;
        foreach (var card in Catalog.Perks)
        {
            if (worker.Level(card.Id) >= card.Cap || !Relevant(card)) continue;
            bool eligible = card.Tier switch
            {
                Tier.Trade => !overtime || canMaster && card.Trade is Trade active && worker.TradeProgress(active) > 0,
                Tier.Mastery => card.Trade is Trade trade && canMaster &&
                    worker.TradeProgress(trade) == Catalog.TradeSize,
                Tier.Evolution => milestone && card.Trade is Trade path && worker.Mastered(path),
                Tier.Legendary => milestone,
                Tier.Veteran or Tier.Supply => overtime,
                _ => false
            };
            if (eligible) yield return card;
        }
    }
}

public sealed partial class Session
{
    public Dictionary<int, Hand> Hands { get; } = [];
    public const int ChoiceDuration = 20 * 60;
    public int ChoiceTicks { get; private set; }
    public bool Voting { get; private set; }
    public bool SpecialPicked { get; private set; }

    internal Hand Personal(Worker worker, Siege world)
    {
        var pool = world.EligiblePerks(worker).ToArray();
        seeds.Shuffle(pool);
        List<int> choices = [];
        void Offer(Upgrade? card)
        {
            if (card != null && choices.Count < 3 && !choices.Contains((int)card.Id)) choices.Add((int)card.Id);
        }

        Offer(pool.FirstOrDefault(p => p.Tier == Tier.Evolution));
        Offer(pool.FirstOrDefault(p => p.Tier == Tier.Legendary && p.Cap == 1)
            ?? pool.FirstOrDefault(p => p.Tier == Tier.Legendary));
        Offer(pool.FirstOrDefault(p => p.Tier == Tier.Mastery));
        var focus = pool.Where(p => p.Tier == Tier.Trade)
            .MaxBy(p => p.Trade is Trade trade ? worker.TradeProgress(trade) : 0);
        if (worker.NextLevel > world.LastWave)
        {
            Offer(pool.FirstOrDefault(p => p.Tier == Tier.Veteran));
            Offer(focus);
        }
        else
        {
            Offer(focus);
            Offer(pool.FirstOrDefault(p => p.Tier == Tier.Trade && p.Trade != focus?.Trade));
        }
        foreach (var card in pool.OrderBy(p => p.Tier == Tier.Supply)) Offer(card);
        return new(choices.ToArray());
    }

    private void Cards(Siege world)
    {
        Hands.Clear();
        Voting = !world.NeedsCards && world.VoteDue;
        if (Voting)
        {
            var options = Catalog.Perks.Where(p => p.Tier == Tier.Fortress && world.Relevant(p) && world.BaseRank(p.Id) < p.Cap)
                .Select(p => (int)p.Id).ToArray();
            seeds.Shuffle(options);
            if (options.Length == 0)
            {
                Voting = false;
                world.Next();
                Go(Page.Yard);
                return;
            }
            var ballot = options.Take(3).ToArray();
            foreach (var worker in world.Crew) Hands[worker.Seat.Number] = new(ballot);
        }
        else
        {
            foreach (var worker in world.Crew)
                if (world.CanPick(worker)) Hands[worker.Seat.Number] = Personal(worker, world);
        }
        ChoiceTicks = ChoiceDuration;
        Go(Page.Cards);
    }

    internal static Perk WinningVote(IEnumerable<Hand> ballots, Hand captain) =>
        (Perk)ballots.GroupBy(h => h.Selected).OrderByDescending(g => g.Count())
            .ThenByDescending(g => g.Key == captain.Selected).ThenBy(g => g.Key).First().Key;

    private void Choose(Siege world)
    {
        bool joined = false;
        foreach (var (id, cmd) in Input.Frame)
            if (cmd.A && Team.Find(id) == null && Team.Join(id) is Seat seat)
            {
                world.Add(seat);
                if (Voting) Hands[seat.Number] = new(Hands.Values.First().Options);
                else if (world.CanPick(world.Crew[^1])) Hands[seat.Number] = Personal(world.Crew[^1], world);
                joined = true;
            }
        if (joined)
        {
            ChoiceTicks = ChoiceDuration;
            Input.Guard();
            return;
        }
        foreach (var seat in Team.Members)
            if (Hands.TryGetValue(seat.Number, out var hand)) hand.Choose(For(seat));
        if (--ChoiceTicks > 0 && Hands.Values.Any(h => !h.Locked)) return;
        if (Voting && Team.Captain is Seat captain)
        {
            world.Fortify(WinningVote(Hands.Values, Hands[captain.Number]));
            Voting = false;
        }
        else
        {
            foreach (var w in world.Crew)
            {
                if (!Hands.TryGetValue(w.Seat.Number, out var hand)) continue;
                world.Award(w, (Perk)hand.Selected);
                SpecialPicked |= Catalog.Perks[hand.Selected].Special;
            }
        }
        Hands.Clear();
        if (world.NeedsCards || world.VoteDue) { Cards(world); return; }
        world.Next();
        Go(Page.Yard);
    }
}
