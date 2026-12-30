namespace GruntWork.Core;

public sealed partial class Siege
{
    private void CommandBoss(Enemy boss)
    {
        if (boss.SpecialTicks > 0)
        {
            if (--boss.SpecialTicks == 0) ResolveSpecial(boss);
            return;
        }

        int phases = boss.Type == Foe.King ? 3 : 2;
        if (boss.Phase >= phases - 1 || boss.Life > boss.Max * (phases - boss.Phase - 1) / phases) return;
        boss.Phase++;
        boss.Attack = 0;
        boss.SpecialTicks = Enemy.SpecialWindup;
        Events.Add(new(Sound.Boss, boss.Position));
        if (Clock >= Duration) return;
        switch (boss.Type)
        {
            case Foe.Captain:
                Spawn(Foe.Shield, 145);
                Spawn(Foe.Shield, -145);
                break;
            case Foe.King:
                Spawn(boss.Phase == 1 ? Foe.Ogre : Foe.Shield, -185);
                Spawn(boss.Phase == 1 ? Foe.Hound : Foe.Drummer, 185);
                break;
        }
    }

    private void ResolveSpecial(Enemy boss)
    {
        Events.Add(new(Sound.Impact, Gate.At));
        switch (boss.Type)
        {
            case Foe.Ram:
                // Recoil after the breach gives the crew time to answer with arrows.
                boss.Distance = .55f;
                StrikeGate(boss, 36);
                break;
            case Foe.Troll:
                StunNearbyCrew(Gate.At);
                Jam(0);
                StrikeGate(boss, 24);
                break;
            case Foe.Captain:
                int guards = Enemies.Count(e => e.Type == Foe.Shield && e.Life > 0);
                StrikeGate(boss, 12 + Math.Min(3, guards) * 9);
                break;
            case Foe.King when boss.Phase == 1:
                if (Incoming == null) FireTower(Towers[0].Ammo > Towers[1].Ammo ? -1 : 1, boss);
                StrikeGate(boss, 18);
                break;
            case Foe.King:
                Jam(1);
                StrikeGate(boss, 40);
                break;
        }
    }
}
