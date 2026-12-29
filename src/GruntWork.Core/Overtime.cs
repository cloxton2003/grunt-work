namespace GruntWork.Core;

public sealed partial class Siege
{
    private readonly int[] fortifications = new int[Catalog.Perks.Length];
    public int BaseRank(Perk id) => fortifications[(int)id];
    public int BaseBonus(Perk id) => BaseRank(id) * Catalog.Get(id).Step;
    public int GateArmor { get; private set; }
    public int GuardTicks { get; private set; }
    private int nextArmor;
    private int bankedShifts;
    public bool NightShift { get; private set; }
    private int revivals;
    private int lastVote;
    internal bool VoteDue => Endless && Wave > LastWave && Wave % 5 == 0 && lastVote != Wave;

    internal void Award(Worker worker, Perk id)
    {
        worker.Skills[(int)id]++;
        switch (id)
        {
            case Perk.Volley:
                foreach (var tower in Towers)
                {
                    if (tower.Ammo == Magazine) Reserve[(int)Item.Arrows]++;
                    else tower.Ammo = Math.Min(Magazine, tower.Ammo + Catalog.Get(id).Step);
                }
                break;
            case Perk.Blitz: bankedShifts++; break;
            case Perk.Plating: nextArmor += Catalog.Get(id).Step; break;
            case Perk.Oil: Reserve[(int)Item.Oil]++; break;
        }
    }

    internal void Fortify(Perk id)
    {
        lastVote = Wave;
        fortifications[(int)id]++;
        if (id == Perk.Gate) Health += Catalog.Get(id).Step;
        Incident = Catalog.Get(id).Name + " / " + Catalog.Get(id).Benefit;
    }

    private void StartDefenses()
    {
        GuardTicks = revivals = 0;
        GateArmor = nextArmor;
        nextArmor = 0;
        if (!Endless) return;
        NightShift = bankedShifts > 0;
        if (NightShift) bankedShifts--;
        Reserve[(int)Item.Arrows] += BaseBonus(Perk.Supplies);
        Spikes = Math.Min(9, Spikes + BaseBonus(Perk.Spikes));
        int repairs = BaseBonus(Perk.Parts);
        if (repairs == 0) return;
        foreach (var building in Towers.Select(t => t.Building).Concat(Machines.Select(m => m.Building))
            .Where(b => b.Damaged).Take(repairs))
            building.Restore();
    }

    private void DamageGate(int hit)
    {
        if (Cheats.HasFlag(Cheat.GlassFortress)) { Health = 0; return; }
        if (GuardTicks > 0) hit = (hit + 1) / 2;
        int absorbed = Math.Min(GateArmor, hit);
        GateArmor -= absorbed;
        Health = Math.Max(Practice ? 1 : 0, Health - (hit - absorbed));
        if (Health > 0 || revivals >= Crew.Count(w => w.Has(Perk.Phoenix))) return;
        revivals++;
        Health = MaxHealth * Catalog.Get(Perk.Phoenix).Step / 100;
        Incident = "PHOENIX / GATE SAVED!";
        IncidentTicks = TickRate * 3;
    }
}
