using System.Numerics;

namespace GruntWork.Core;

public sealed class Building(Vector2 position)
{
    public Vector2 Position { get; } = position;
    public const int Full = 2 * Siege.TickRate;
    public int Integrity { get; private set; } = Full;
    public bool Damaged => Integrity < Full;
    public bool Disabled { get; private set; }

    internal void Hit(int damage)
    {
        Integrity = Math.Max(0, Integrity - damage);
        if (Integrity == 0) Disabled = true;
    }

    internal void Extinguish()
    {
        Integrity = Full;
        Disabled = false;
    }
}

public enum Missile { Arrow, Boulder }

public sealed record IncomingShot(Missile Kind, Building Target, int Launch)
{
    public int Flight => (Kind == Missile.Boulder ? 3 : 2) * Siege.TickRate;
}

public sealed partial class Siege
{
    public const int BlastRadius = 86;
    // Mirror the well with the forge, leaving the central loading dock clear.
    public Vector2 Well => new(Map == Keep.Frostfang ? 835 : 445, 485);
    public const int WellRadius = 56;
    private const int WaterReach = WellRadius + 20;
    public IncomingShot? Incoming { get; private set; }

    private void Bombardment()
    {
        // Artillery fires from behind the attackers, independently of the melee spawns.
        if (Clock is 8 * TickRate or 40 * TickRate)
        {
            int index = Clock == 8 * TickRate ? Wave % 2 : 1 - Wave % 2;
            var tower = Towers[index];
            if (tower.Building.Disabled) tower = Towers[1 - index];
            if (!tower.Building.Disabled) Launch(Missile.Arrow, tower.Building);
        }
        if (Clock == 24 * TickRate && (Wave >= 2 || Practice))
        {
            var targets = Machines.Where(m => (Practice || m.Recipe.Wave <= Wave) && !m.Building.Disabled).ToArray();
            if (targets.Length > 0) Launch(Missile.Boulder, targets[surprises.Next(targets.Length)].Building);
        }
        if (Incoming is not { } shot || Clock - shot.Launch < shot.Flight) return;
        Incoming = null;
        var site = shot.Target.Position;
        Events.Add(new(Sound.Impact, site));
        shot.Target.Hit(shot.Kind == Missile.Boulder ? Building.Full : Building.Full / 2);
        if (shot.Kind != Missile.Boulder) return;
        Impact = site;
        ImpactTicks = TickRate * 5;
        foreach (var worker in Crew)
            if (Vector2.DistanceSquared(worker.Position, site) < BlastRadius * BlastRadius)
            {
                worker.Stumble = 27;
                worker.Say("DUCK!");
            }
    }

    private void Launch(Missile kind, Building target)
    {
        Incoming = new(kind, target, Clock);
        Incident = kind == Missile.Boulder ? "CATAPULT / DODGE!" : "INCOMING ARROWS!";
        IncidentTicks = Incoming.Flight;
        Events.Add(new(Sound.Boss, target.Position));
    }

    private bool RepairNearby(Worker worker)
    {
        Building? target = null;
        if (worker.Stopped)
        {
            foreach (var tower in Towers)
                if (Nearby(tower.Building, 62)) target = tower.Building;
            foreach (var machine in Machines)
                if (Nearby(machine.Building, 92)) target = machine.Building;
        }

        bool Nearby(Building building, int radius) => building.Damaged &&
            Vector2.DistanceSquared(worker.Position, building.Position) <= radius * radius;

        if (target == null) return false;
        if (!worker.HasWater)
        {
            if (worker.NoticeTicks == 0) worker.Say("FETCH WATER!");
            return false;
        }

        worker.Repairing = target;
        worker.Focus = null;
        worker.Progress = 0;
        worker.HasWater = false;
        target.Extinguish();
        worker.Say("FIRE OUT!");
        Events.Add(new(Sound.Splash, target.Position) { OperatorSeat = worker.Seat.Number });
        Events.Add(new(Sound.Quench, target.Position));
        return true;
    }
}
