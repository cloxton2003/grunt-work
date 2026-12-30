using System.Numerics;

namespace GruntWork.Core;

public sealed partial class Siege
{
    public const int StoneCapacity = 4, StoneFlight = 36, Reload = 3 * TickRate;
    public Pad Catapult { get; }
    public int Stones { get; private set; }
    public int ReloadTicks { get; private set; }
    public Enemy? StoneTarget { get; private set; }
    public int FlightTicks => Math.Max(0, ReloadTicks - (Reload - StoneFlight));

    // Reserve at launch to coordinate the towers, but use the surviving armour at impact.
    private readonly Queue<(int Tick, Enemy Target, float Damage, bool Piercing, float Reserved)> arrows = new();

    private void ResolveArrows()
    {
        while (arrows.TryPeek(out var hit) && hit.Tick <= Clock)
        {
            arrows.Dequeue();
            hit.Target.Incoming -= hit.Reserved;
            if (hit.Target.Life <= 0) continue;
            hit.Target.Life -= hit.Target.ArrowDamage(hit.Damage, hit.Piercing);
            if (!hit.Piercing) StripArmor(hit.Target, 1);
        }
    }

    private Enemy? ArrowTarget(Archer tower, bool pierce)
    {
        bool crossfire = Campaign && Crew.Count <= 2;
        Enemy? target = null;
        float priority = float.NegativeInfinity;
        foreach (var enemy in Enemies)
        {
            int lane = enemy.Lane * tower.Side;
            if (enemy.Life <= enemy.Incoming || !crossfire && lane < -100 && enemy.Distance < .86f) continue;
            float score = enemy.Distance + (lane >= 0 ? .22f : 0) + enemy.ArrowPriority;
            if (enemy == StoneTarget && (enemy.Plates > 0 || enemy.Life <= enemy.Incoming + enemy.StoneDamage)) continue;
            if (score > priority) { target = enemy; priority = score; }
        }
        if (target == null) return null;
        if (!pierce && target.Type != Foe.Shield && !target.Boss)
        {
            // An intact shield screens the rank behind it, but not a runner out in front.
            foreach (var guard in Enemies)
            {
                if (guard.Type != Foe.Shield || guard.Plates == 0 || guard.Life <= guard.Incoming ||
                    guard.Lane * target.Lane <= 0 || guard.Distance < target.Distance) continue;
                return guard == StoneTarget ? null : guard;
            }
        }
        return target;
    }

    private void Shoot(Archer tower)
    {
        if (tower.Recoil > 0) tower.Recoil--;
        if (tower.Building.Disabled) return;
        if (tower.Cooldown > 0) tower.Cooldown--;
        bool volley = tower.Charge > 0;
        if (!volley && (tower.Ammo == 0 || tower.Cooldown > 0)) return;
        int piercing = tower.Pierce;
        int damageBonus = volley ? tower.VolleyBonus : BaseBonus(Perk.Archers);
        int shots = volley ? 2 + tower.Charge * 2 + piercing : 1;
        var origin = tower.Bow;
        for (int i = 0; i < shots; i++)
        {
            bool pierce = i < piercing;
            var target = ArrowTarget(tower, pierce);
            if (target == null) break;
            if (i == 0)
            {
                if (volley) { tower.Charge = 0; tower.Pierce = tower.VolleyBonus = 0; }
                else if (!Cheats.HasFlag(Cheat.UnlimitedAmmo)) tower.Ammo--;
                tower.Cooldown = (int)Math.Round((tower.Building.Damaged ? 54 : 36) / (1 + BaseBonus(Perk.Bows) / 100f));
                tower.Recoil = 14;
            }
            float damage = (volley ? 2 : 1) * (1 + damageBonus / 100f);
            float reserved = target.ArrowDamage(damage, pierce);
            target.Incoming += reserved;
            arrows.Enqueue((Clock + ArrowFlight, target, damage, pierce, reserved));
            Events.Add(new(Sound.Volley, origin, target.Position - new Vector2(0, 22)));
        }
    }

    private void Burn()
    {
        if (Traps.Count > 0 && FireTicks == 0)
        {
            float range = .76f - .08f * Math.Min(3, Traps.Peek());
            int crowd = 0;
            foreach (var e in Enemies)
                if (e.Distance >= range && e.Life > 0 && (++crowd >= 2 || e.Heavy || e.Distance >= 1))
                {
                    FireLevel = Traps.Dequeue();
                    FireTicks = 90 + FireLevel * 30;
                    Events.Add(new(Sound.Oil, new(640, 175)));
                    break;
                }
        }
        if (FireTicks <= 0) return;
        if (FireTicks % 30 == 0)
            foreach (var enemy in Enemies)
                if (enemy.Distance >= .76f - .08f * Math.Min(3, FireLevel))
                    enemy.Life -= enemy.Plates > 0 ? 2 : 4;
        FireTicks--;
    }

    private void AdvanceStone()
    {
        if (ReloadTicks > 0) ReloadTicks--;
        if (StoneTarget is Enemy target && FlightTicks == 0)
        {
            StoneTarget = null;
            if (target.Life > 0 && Enemies.Contains(target))
            {
                target.Life -= target.StoneDamage;
                StripArmor(target, target.Plates);
                target.Attack = 0;
                target.SpecialTicks = 0;
            }
            Events.Add(new(Sound.Crush, target.Position));
        }
    }

    private void LaunchStone()
    {
        if (ReloadTicks != 0 || Stones == 0) return;
        Enemy? best = null;
        float priority = -1;
        foreach (var enemy in Enemies)
        {
            if (!enemy.StoneWorthy || enemy.Life <= enemy.Incoming) continue;
            float score = enemy.StonePriority * 2 + enemy.Distance;
            if (score <= priority) continue;
            priority = score;
            best = enemy;
        }
        if (best == null) return;
        Stones--;
        StoneTarget = best;
        ReloadTicks = Reload;
        Events.Add(new(Sound.Launch, Catapult.At));
        Events.Add(new(Sound.Whistle, best.Position));
    }

    private void StripArmor(Enemy target, int plates)
    {
        if (target.Plates == 0) return;
        target.Plates = Math.Max(0, target.Plates - plates);
        if (target.Plates == 0) Events.Add(new(Sound.Shatter, target.Position));
    }
}
