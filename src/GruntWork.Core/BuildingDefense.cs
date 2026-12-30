using System.Numerics;

namespace GruntWork.Core;

public sealed class Building(Vector2 position)
{
    public Vector2 Position { get; } = position;
    public const int Full = 2 * Siege.TickRate;
    public int Integrity { get; private set; } = Full;
    public bool Damaged => Integrity < Full;
    public bool Disabled => Integrity == 0;
    public bool Burning { get; private set; }
    public bool NeedsKit => Damaged && !Burning;

    internal void Hit(Missile kind)
    {
        Burning = kind == Missile.Arrow;
        Integrity = Math.Max(0, Integrity - Full / 2);
    }

    internal void Restore()
    {
        Integrity = Full;
        Burning = false;
    }
}

public enum Missile { Arrow, Boulder }

public sealed record IncomingShot(Missile Kind, Building Target, int Launch)
{
    public Vector2? Origin { get; init; }
    public int Flight => (Kind == Missile.Boulder ? 3 : 2) * Siege.TickRate;
}

public sealed partial class Siege
{
    public const int BlastRadius = 86;
    public const int WellRadius = 45;
    private const int WaterReach = WellRadius + 20;
    public IncomingShot? Incoming { get; private set; }

    private void Bombardment()
    {
        // Early drills teach repairs. Later, killing the specialists prevents the shot.
        if (Incoming == null && (Practice || Wave <= 5))
        {
            if (Clock is 8 * TickRate or 40 * TickRate)
            {
                int side = Wave % 2 == 0 ? -1 : 1;
                FireTower(Clock == 8 * TickRate ? side : -side);
            }
            if (Clock == 24 * TickRate && (Wave >= 2 || Practice)) BombardWorkshop();
        }
        if (Incoming is not { } shot || Clock - shot.Launch < shot.Flight) return;
        Incoming = null;
        var site = shot.Target.Position;
        Events.Add(new(Sound.Impact, site));
        shot.Target.Hit(shot.Kind);
        if (shot.Kind != Missile.Boulder) return;
        Impact = site;
        ImpactTicks = TickRate * 5;
        StunNearbyCrew(site);
    }

    private void FireTower(int side, Enemy? attacker = null)
    {
        var tower = Tower(side);
        if (tower.Building.Disabled) tower = Tower(-side);
        if (!tower.Building.Disabled) Launch(Missile.Arrow, tower.Building, attacker);
    }

    private void BombardWorkshop(Enemy? attacker = null)
    {
        // Never disable the workshops needed to produce repair kits.
        var targets = Machines.Where(m => (HasCaravan || m.Recipe.Wave <= Wave) && !m.Building.Damaged).ToArray();
        if (targets.Length > 0) Launch(Missile.Boulder, targets[surprises.Next(targets.Length)].Building, attacker);
    }

    private void StunNearbyCrew(Vector2 site)
    {
        foreach (var worker in Crew)
            if (Vector2.DistanceSquared(worker.Position, site) < BlastRadius * BlastRadius)
            {
                worker.Stumble = 27;
                worker.Say("DUCK!");
            }
    }

    private void Launch(Missile kind, Building target, Enemy? attacker)
    {
        Incoming = new(kind, target, Clock) { Origin = attacker?.Position };
        Incident = kind == Missile.Boulder ? "CATAPULT / DODGE!" : "INCOMING ARROWS!";
        IncidentTicks = Incoming.Flight;
        Events.Add(new(Sound.Whistle, target.Position));
    }

    public const int GateRepair = 30;
    private int GateRepairLimit => Rebuilding ? RebuildTarget : MaxHealth;
    public bool GateNeedsKit => Active(Gate) && Health < GateRepairLimit;
    public bool NeedsKit => GateNeedsKit || Machines.Any(m => m.Building.NeedsKit);

    private bool RepairNearby(Worker worker)
    {
        if (!worker.Stopped) return false;
        foreach (var tower in Towers)
        {
            var site = tower.Building;
            if (site.Burning && Vector2.DistanceSquared(worker.Position, site.Position) <= 62 * 62)
                return Extinguish(worker, site);
        }

        if (worker.UsedKitThisStop) return false;
        // The gate and middle workshop overlap. Spend just one kit at the closer site.
        float gateDistance = Vector2.DistanceSquared(worker.Position, Gate.At);
        bool atGate = GateNeedsKit && gateDistance <= 65 * 65;
        foreach (var machine in Machines)
        {
            var site = machine.Building;
            if (!site.NeedsKit) continue;
            float distance = Vector2.DistanceSquared(worker.Position, site.Position);
            if (distance > 92 * 92 || atGate && gateDistance <= distance) continue;
            if (!UseKit(worker)) return false;
            worker.Repairing = site;
            site.Restore();
            worker.Say("REPAIRED!");
            Events.Add(new(Sound.Hammer, site.Position));
            return true;
        }

        if (!atGate || !UseKit(worker)) return false;
        int repair = Math.Min(GateRepairLimit - Health, Rebuilding ? GateRepair : worker.Repair);
        Health += repair;
        worker.Restored += repair;
        if (!Rebuilding)
        {
            Spikes = Math.Min(9, Spikes + worker.SpikesPerKit);
            GuardTicks = Math.Max(GuardTicks, TickRate * worker.Bonus(Perk.Reinforced));
            if (GateArmor < Armor) GateArmor = Math.Min(Armor, GateArmor + worker.Bonus(Perk.Fortress));
        }
        worker.Say($"+{repair} HP");
        Events.Add(new(Sound.GatePatch, Gate.At));
        return true;
    }

    private bool Extinguish(Worker worker, Building target)
    {
        if (!worker.HasWater)
        {
            if (worker.NoticeTicks == 0) worker.Say("FETCH WATER!");
            return false;
        }

        worker.Repairing = target;
        worker.Focus = null;
        worker.Progress = 0;
        worker.HasWater = false;
        target.Restore();
        worker.Say("FIRE OUT!");
        Events.Add(new(Sound.Splash, target.Position) { OperatorSeat = worker.Seat.Number });
        Events.Add(new(Sound.Quench, target.Position));
        return true;
    }

    private static bool UseKit(Worker worker)
    {
        if (worker.Cargo != Item.Kit || worker.Count == 0)
        {
            if (worker.NoticeTicks == 0) worker.Say("FETCH A KIT!");
            return false;
        }
        if (--worker.Count == 0) worker.Cargo = Item.None;
        worker.KitsUsed++;
        worker.UsedKitThisStop = true;
        worker.Focus = null;
        worker.Progress = 0;
        return true;
    }
}
