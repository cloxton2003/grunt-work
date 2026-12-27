namespace GruntWork.Core;

public sealed partial class Siege
{
    public bool Campaign { get; }
    public bool HasCaravan => Practice || Campaign;
    public bool Packing { get; private set; }
    public bool CanDepart => Practice || Packing;
    public bool FinalBase => Campaign && BaseNumber == 3;
    public int DepartureWave => BaseNumber == 1 ? 5 : 10;
    public bool EndsLeg => Campaign && !FinalBase && Wave == DepartureWave;
    public const int RebuildTarget = 100;
    public bool Rebuilding { get; private set; }
    public int BaseNumber { get; private set; } = 1;
    private Siege? previousBase;
    public const int RetreatDuration = 3 * TickRate;
    private int retreatTicks;
    public Keep? RetreatDestination => retreatTicks > 0 ? previousBase?.Map : null;
    public Keep Destination => Map switch
    {
        Keep.Mudwall => Keep.Frostfang,
        Keep.Frostfang => Keep.Bogkeep,
        _ => Keep.Mudwall
    };

    // Resolve before Session checks for defeat. Held courtyards stay frozen,
    // but workers and cart contents belong to the column, never to both sites.
    internal Siege ResolveTerritory(Party team, Random seeds)
    {
        if (Health == 0 && previousBase is { } fallback)
        {
            // Keep the breached gate on screen before moving the entire party.
            if (++retreatTicks <= RetreatDuration) return this;
            MoveColumnTo(fallback);
            fallback.Packing = false;
            fallback.Clock = Cheats.HasFlag(Cheat.MandatoryOvertime) ? -1 : -600;
            fallback.Pressure();
            fallback.Announce("BASE LOST! FALL BACK");
            return fallback;
        }
        if (Road is not { Captured: true }) return this;

        Road = null;
        departurePositions.Clear();
        var next = new Siege(team, Mode.Campaign, Relaxed, seeds.Next(), Destination, Cheats)
        {
            previousBase = this,
            BaseNumber = BaseNumber + 1,
            Wave = Wave + 1,
            Rebuilding = true,
            Health = 40
        };
        MoveColumnTo(next);
        next.Pressure();
        next.Announce("CAPTURED! REBUILD THE GATE");
        return next;
    }

    private void MoveColumnTo(Siege destination)
    {
        destination.Crew.Clear();
        foreach (var worker in Crew)
        {
            var arrival = new System.Numerics.Vector2(365 + worker.Seat.Number * 105, 495);
            worker.Position = Outside(arrival, destination.Well, WaterReach + 1);
            worker.Motion = default;
            worker.Focus = null;
            worker.Repairing = null;
            worker.Progress = worker.Stroke = 0;
            worker.NoticeTicks = 0;
            destination.Crew.Add(worker);
        }
        Crew.Clear();
        destination.PeakCrew = Math.Max(destination.PeakCrew, destination.Crew.Count);
        Improvements.CopyTo(destination.Improvements, 0);
        foreach (var item in CaravanGoods)
        {
            // At the end of the route, unload into the usual pickup stations.
            if (destination.FinalBase) destination.Reserve[(int)item] += CaravanStock(item);
            else destination.caravan[item] = CaravanStock(item);
        }
        caravan.Clear();
        destination.Events.Clear();
    }

    private void FinishRebuild()
    {
        Rebuilding = false;
        Health = MaxHealth;
        Announce(FinalBase ? "FINAL STAND! HOLD THE GATE" : "BASE SECURED! HOLD THE GATE");
    }

    private void Announce(string message)
    {
        Incident = message;
        IncidentTicks = 4 * TickRate;
        Events.Add(new(Sound.Horn, new(640, 200)));
    }
}
