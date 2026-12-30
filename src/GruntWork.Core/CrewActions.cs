using System.Numerics;

namespace GruntWork.Core;

public sealed partial class Siege
{
    private readonly Random surprises;
    public Vector2 Impact { get; private set; }
    public int ImpactTicks { get; private set; }
    public int Spikes { get; private set; }
    public int OvertimeTicks { get; private set; }
    public int BrewTicks { get; private set; }
    public const int RallyCost = 2 * TickRate;
    public const int RallyDuration = 10 * TickRate;
    public const int EncoreSeconds = 3;
    public int RallyCharge { get; private set; }
    public int RallyTicks { get; private set; }
    public int RallySeconds => (RallyTicks + TickRate - 1) / TickRate;
    public const int DrumInterval = TickRate / 4;
    public int DrumPhase { get; private set; }
    public bool BandOccupied => Drummer != null;
    public Worker? Drummer => Clock >= 0 && RallyCharge < RallyCost && Road == null && !Cleared
        ? Crew.FirstOrDefault(w => w.Stopped && Vector2.DistanceSquared(w.Position, Band) <= 48 * 48)
        : null;

    private float rallyBoost;
    private bool Supported(Worker target, Perk perk) => Crew.Count == 1 ? target.Has(perk) :
        Crew.Any(w => w != target && w.Has(perk) && Vector2.DistanceSquared(w.Position, target.Position) <= 175 * 175);

    private void EndRally()
    {
        rallyBoost = 0;
        foreach (var worker in Crew) worker.RallySlots = 0;
    }

    private void RallyBand()
    {
        if (RallyTicks > 0 && --RallyTicks == 0) EndRally();
        if (RallyCharge == RallyCost) return;
        if (Drummer is not Worker leader)
        {
            DrumPhase = RallyCharge = 0;
            return;
        }
        DrumPhase = (DrumPhase + 1) % (2 * DrumInterval);
        if (DrumPhase % DrumInterval == 0) Events.Add(new(Sound.Drum, Band));
        RallyCharge = Math.Min(RallyCost, RallyCharge + Math.Max(1, leader.Bonus(Perk.Motivator)));
        if (RallyCharge != RallyCost) return;
        DrumPhase = 0;
        rallyBoost = leader.Bonus(Perk.Chief) / 100f;
        foreach (var worker in Crew) worker.RallySlots = leader.Bonus(Perk.Warlord);
        RallyTicks = RallyDuration;
        Events.Add(new(Sound.Horn, Band));
    }

    private void Encore(Archer tower, Worker courier)
    {
        if (RallyTicks == 0 || tower.ExtendedRally) return;
        tower.ExtendedRally = true;
        RallyTicks += EncoreSeconds * TickRate;
        courier.Say($"RALLY +{EncoreSeconds}S!");
    }

    public string Incident { get; private set; } = "";
    public int IncidentTicks { get; private set; }
    public List<(Vector2 From, Vector2 To, Item Item, int Age)> Throws { get; } = [];

    private void Traits(Worker w, Vector2 move)
    {
        if (w.NoticeTicks > 0) w.NoticeTicks--;
        if (w.Stumble > 0) w.Stumble--;
        if (w.Character.Talent == Talent.Speedy && move.LengthSquared() > .1f && ++w.RunningTicks >= TickRate * 6)
        {
            w.RunningTicks = 0;
            if (surprises.Next(3) == 0)
            {
                w.Stumble = 22;
                w.Say("OOF!");
                Events.Add(new(Sound.Chop, w.Position));
            }
        }
        if ((w.Character.Talent is Talent.Cute or Talent.Royal) && ++w.GiftTicks >= TickRate * 15)
        {
            w.GiftTicks = 0;
            Item gift = w.Character.Talent == Talent.Royal ? Item.Arrows : (Item)surprises.Next(1, 5);
            Reserve[(int)gift]++;
            w.Say("GIFT +" + gift.ToString().ToUpperInvariant());
            Events.Add(new(Sound.Craft, w.Position));
        }
        if (w.Cargo != Item.Ore) w.SmeltTicks = 0;
        else if (w.SmeltSeconds > 0 && ++w.SmeltTicks >= TickRate * w.SmeltSeconds)
        {
            if (w.Has(Perk.Echo)) Reserve[(int)Item.Iron] += w.Count;
            w.Cargo = Item.Iron;
            w.SmeltTicks = 0;
            w.Say("HOT IRON!");
            Events.Add(new(Sound.Forge, w.Position));
        }
    }

    private void Toss(Worker sender, Vector2 aim)
    {
        float range = sender.ThrowRange;
        bool InReach(Vector2 target)
        {
            var delta = target - sender.Position;
            return delta.LengthSquared() <= range * range &&
                (aim == Vector2.Zero || Vector2.Dot(delta, aim) >= .5f * delta.Length() * aim.Length());
        }
        var receiver = Crew.Where(w => w != sender && w.Count < w.CapacityFor(sender.Cargo)
            && (w.Count == 0 || w.Cargo == sender.Cargo) && InReach(w.Position))
            .MinBy(w => Vector2.DistanceSquared(sender.Position, w.Position));
        Item cargo = sender.Cargo;
        if (receiver != null)
        {
            int amount = Math.Min(sender.Count, receiver.CapacityFor(sender.Cargo) - receiver.Count);
            receiver.Count += amount;
            receiver.Cargo = cargo;
            if (cargo == Item.Ore && receiver.Has(Perk.Furnace) && receiver.Count == amount)
            {
                receiver.Cargo = Item.Iron;
                if (receiver.Has(Perk.Echo)) Reserve[(int)Item.Iron] += amount;
            }
            sender.Count -= amount;
            if (sender.Count == 0)
            {
                sender.Cargo = Item.None;
                sender.SmeltTicks = 0;
            }
            sender.Passes++;
            if (sender.Has(Perk.Toss)) sender.Sprint = Math.Max(sender.Sprint, sender.DeliverySprint(false));
            if (sender.Has(Perk.Relay))
            {
                int duration = sender.Bonus(Perk.Relay) * TickRate;
                sender.Sprint = Math.Max(sender.Sprint, duration);
                receiver.Sprint = Math.Max(receiver.Sprint, duration);
            }
            receiver.Say("GOT IT!");
            sender.Say("CATCH!");
            var end = receiver.Position;
            Throws.Add((sender.Position, end, cargo, 0));
            Events.Add(new(Sound.Pickup, end));
        }
        else
        {
            var pad = Pads.Where(p => Accepts(p, cargo) && InReach(p.At))
                .MinBy(p => Vector2.DistanceSquared(sender.Position, p.At));
            if (pad == null) { sender.Say("TOO FAR!"); return; }
            sender.Say("CATCH!");
            Deposit(sender, pad, thrown: true);
        }
    }

    private void YardEvents()
    {
        for (int i = Throws.Count - 1; i >= 0; i--)
        {
            var flight = Throws[i];
            if (++flight.Age >= 16) Throws.RemoveAt(i);
            else Throws[i] = flight;
        }
        if (GuardTicks > 0) GuardTicks--;
        if (ImpactTicks > 0) ImpactTicks--;
        if (IncidentTicks > 0) IncidentTicks--;
        if (OvertimeTicks > 0) OvertimeTicks--;
        if (BrewTicks > 0) BrewTicks--;
        if (Clock == Duration - TickRate * 10)
        {
            Incident = "LAST PUSH!";
            IncidentTicks = TickRate * 2;
            Events.Add(new(Sound.Boss, new(640, 100)));
        }
        if (Clock != TickRate * 18 || Practice || Wave < 2) return;
        IncidentTicks = TickRate * 4;
        switch (surprises.Next(3))
        {
            case 0:
                Incident = "SUPPLY DROP / +3 ARROWS";
                Reserve[(int)Item.Arrows] += 3;
                break;
            case 1:
                Incident = "BERSERKER BREW / SPEED UP";
                BrewTicks = TickRate * 7;
                break;
            default:
                OvertimeTicks = IncidentTicks;
                Incident = "OVERTIME / DOUBLE WORK";
                foreach (var worker in Crew) worker.Say("NO BREAKS?");
                break;
        }
        Events.Add(new(Sound.Craft, new(640, 400)));
    }
}
