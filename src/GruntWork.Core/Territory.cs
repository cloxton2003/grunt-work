namespace GruntWork.Core;

public sealed partial class Siege
{
    public bool Campaign { get; }
    public bool HasCaravan => Practice || Campaign;
    public const int RebuildTarget = 100;
    public bool Rebuilding { get; private set; }
    public int BaseNumber { get; private set; } = 1;
    private Siege? previousBase;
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
            MoveColumnTo(fallback);
            fallback.Announce("BASE LOST! FALL BACK");
            return fallback;
        }
        if (Road is not { Captured: true }) return this;

        Road = null;
        departurePositions.Clear();
        var next = new Siege(team, Mode.Campaign, Relaxed, seeds.Next(), Destination)
        {
            previousBase = this,
            BaseNumber = BaseNumber + 1,
            Rebuilding = true,
            Health = 40
        };
        MoveColumnTo(next);
        next.Announce("CAPTURED! REBUILD THE GATE");
        return next;
    }

    private void MoveColumnTo(Siege destination)
    {
        destination.Crew.Clear();
        foreach (var worker in Crew)
        {
            worker.Position = new(365 + worker.Seat.Number * 105, 495);
            worker.Motion = default;
            worker.Focus = null;
            worker.Repairing = null;
            worker.Progress = worker.Stroke = 0;
            worker.NoticeTicks = 0;
            destination.Crew.Add(worker);
        }
        Crew.Clear();
        foreach (var item in CaravanGoods) destination.caravan[item] = CaravanStock(item);
        caravan.Clear();
        destination.Events.Clear();
    }

    private void FinishRebuild()
    {
        Rebuilding = false;
        Announce("BASE SECURED! STOCK THE CART");
    }

    private void Announce(string message)
    {
        Incident = message;
        IncidentTicks = 4 * TickRate;
        Events.Add(new(Sound.Horn, new(640, 200)));
    }
}
