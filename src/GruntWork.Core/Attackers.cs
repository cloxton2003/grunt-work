using System.Numerics;

namespace GruntWork.Core;

public sealed class Enemy(Foe type, int lane, float hp, float speed, int damage)
{
    public Foe Type { get; } = type;
    public int Lane { get; } = lane;
    public float Max { get; } = hp;
    public float Life = hp;
    public float Incoming;
    public int Damage { get; } = damage;
    public float Speed { get; } = speed;
    public bool Boss => Type is Foe.Ram or Foe.Troll or Foe.Captain or Foe.King;
    public bool Heavy => Boss || Type is Foe.Ogre or Foe.Giant or Foe.Engine or Foe.Infantry;
    public int Plates { get; internal set; } = type switch
    {
        Foe.Shield => 3,
        Foe.Infantry or Foe.Giant => 5,
        Foe.Engine or Foe.Ram or Foe.King => 8,
        _ => 0
    };
    public bool StoneWorthy => Heavy || Plates > 0;
    public bool Ranged => Type == Foe.Engine || Hits == 0 && Type is (Foe.FireArcher or Foe.Engineer);
    public int Windup => Type switch
    {
        Foe.Engine => 5 * Siege.TickRate,
        Foe.Giant => 3 * Siege.TickRate,
        _ when Ranged => 2 * Siege.TickRate,
        _ => Heavy ? 106 : 75
    };
    public int Attack, Hits, Phase;
    public int SpecialTicks { get; internal set; }
    public const int SpecialWindup = 3 * Siege.TickRate;
    public string Intent => Type switch
    {
        Foe.Ram => "BREACH",
        Foe.Troll => "QUAKE",
        Foe.Captain => "SHIELD CHARGE",
        Foe.King when Phase == 1 => "FIRE VOLLEY",
        Foe.King => "ROYAL DECREE",
        _ => ""
    };
    public float Distance;
    public Vector2 Position => new(640 + Lane * (1 - .62f * Distance), Boss ? 139 + 53 * Distance : 89 + 101 * Distance);

    internal float ArrowPriority => Type switch
    {
        Foe.FireArcher or Foe.Engineer when Ranged => .48f,
        Foe.Hound or Foe.Drummer or Foe.Sapper => .26f,
        _ when Plates > 0 => -.14f,
        _ when Boss => .14f,
        _ => 0
    };
    internal float ArrowDamage(float damage, bool piercing) => Plates > 0 && !piercing ? damage * .5f : damage;
    internal int StoneDamage => Type is Foe.Giant or Foe.Engine ? 10 : 5;
    internal int StonePriority => Type switch
    {
        _ when SpecialTicks > 0 => 4,
        Foe.Engine => 3,
        _ when Plates > 0 => 2,
        _ => 1
    };
}

public sealed partial class Siege
{
    private readonly HashSet<Foe> announced = [];
    public string Reaction { get; private set; } = "";
    public int ReactionTicks { get; private set; }

    private void AnnounceThreat(Enemy unit)
    {
        if (unit.Boss)
        {
            Events.Add(new(Sound.Horn, unit.Position));
            Events.Add(new(Sound.Boss, unit.Position));
        }
        else if (ReactionTicks > 0) return;
        if (!announced.Add(unit.Type)) return;
        string? line = unit.Type switch
        {
            Foe.Shield => "THEY BROUGHT DOORS! FETCH ORE!",
            Foe.Infantry => "TIN LUNCHES! LOAD THE CATAPULT!",
            Foe.Hound => "BAD DOGS! MORE ARROWS!",
            Foe.Sapper => "HIDE THE GOOD HAMMERS! SAPPERS!",
            Foe.FireArcher => "FLAMING ARROWS! FETCH THE BUCKET!",
            Foe.Engineer => "ENGINEERS! DON'T LET 'EM BUILD!",
            Foe.Engine => "THEY BUILT IT. NOW FLING ORE!",
            Foe.Drummer when RallyTicks > 0 => "OUR BAND'S DROWNING THEM OUT!",
            Foe.Drummer when RallyCharge < RallyCost => "OUR RALLY BEATS THEIR DRUMS!",
            Foe.Drummer => "THEIR BAND'S FASTER! BOIL THE OIL!",
            Foe.Giant => "THAT HILL'S WALKING! LOAD ORE!",
            Foe.Ram => "IRON RAM! ANSWER THE DOOR WITH ORE!",
            Foe.Troll => "TROLL! MIND THE BIG END OF THAT CLUB!",
            Foe.Captain => "CAPTAIN! HERE COME THE INTERNS!",
            Foe.King => "THE KING! QUICK, HIDE THE SILVER!",
            _ => null
        };
        if (line == null) return;
        Reaction = line;
        ReactionTicks = 3 * TickRate;
    }

    private void March()
    {
        bool leftDrum = RallyTicks == 0 && Enemies.Exists(e => e.Type == Foe.Drummer && e.Lane < 0 && e.Life > 0);
        bool rightDrum = RallyTicks == 0 && Enemies.Exists(e => e.Type == Foe.Drummer && e.Lane > 0 && e.Life > 0);
        // Engines and reinforcements spawned by attackers start moving on the following tick.
        int marching = Enemies.Count;
        for (int i = 0; i < marching; i++)
        {
            var enemy = Enemies[i];
            if (enemy.Life > 0) Advance(enemy, enemy.Lane < 0 ? leftDrum : rightDrum);
            if (enemy.Life > 0) continue;
            if (Endless) Score += enemy.Boss ? 250 : 10;
            Events.Add(new(Sound.Break, enemy.Position, new(enemy.Boss ? 1 : 0, 0)));
        }
        Enemies.RemoveAll(e => e.Life <= 0);
    }

    private void Advance(Enemy enemy, bool drumming)
    {
        if (enemy.SpecialTicks > 0) return;
        float reach = enemy.Ranged ? .34f : 1;
        if (enemy.Distance < reach)
        {
            float pace = enemy.Type == Foe.Ram && enemy.Distance > .68f ? 3 : 1;
            if (drumming && enemy.Type != Foe.Drummer && !enemy.Boss) pace *= 1.4f;
            if (enemy.Heavy && (Clock + Math.Abs(enemy.Lane)) % 42 == 0)
                Events.Add(new(Sound.Stomp, enemy.Position));
            if (enemy.Type == Foe.Drummer && drumming && Clock % 36 == 0) Events.Add(new(Sound.Drum, enemy.Position));
            enemy.Distance = Math.Min(reach, enemy.Distance + enemy.Speed * pace);
            return;
        }
        if (enemy.Ranged)
        {
            enemy.Attack = Math.Min(enemy.Windup, enemy.Attack + 1);
            if (enemy.Attack < enemy.Windup || enemy.Type != Foe.Engineer && Incoming != null) return;
            enemy.Hits++;
            enemy.Attack = 0;
            if (enemy.Type == Foe.Engineer)
            {
                var engine = CreateEnemy(Foe.Engine, enemy.Lane);
                engine.Distance = enemy.Distance;
                Enemies.Add(engine);
                AnnounceThreat(engine);
            }
            else if (enemy.Type == Foe.FireArcher) FireTower(Math.Sign(enemy.Lane), enemy);
            else BombardWorkshop(enemy);
            return;
        }
        enemy.Attack += Enraged ? 4 : 1;
        if (enemy.Attack < enemy.Windup) return;
        enemy.Hits++;
        if (Spikes > 0)
        {
            enemy.Life -= 5;
            Spikes--;
        }
        enemy.Attack = enemy.Type == Foe.Troll && enemy.Phase > 0 && enemy.Hits % 3 != 0 ? 55 : 0;
        if (enemy.Type == Foe.Sapper) Jam(enemy.Lane > 0 ? 0 : 1);
        if (enemy.Type == Foe.Giant) StunNearbyCrew(Gate.At);
        if (enemy.Type == Foe.Captain && enemy.Phase > 0 && Clock < Duration && enemy.Hits % 3 == 0)
            Spawn(Foe.Shield, enemy.Hits % 2 == 0 ? 145 : -145);
        if (enemy.Type == Foe.King && enemy.Phase == 2) Jam(enemy.Hits % 2);
        StrikeGate(enemy, enemy.Damage);
    }

    private void Jam(int index)
    {
        var target = Machines[index];
        target.Jammed = 2 * TickRate;
        Events.Add(new(Sound.Forge, target.Building.Position));
    }

    private void StrikeGate(Enemy enemy, int damage)
    {
        if (!Cheats.HasFlag(Cheat.InvincibleGate)) DamageGate(damage * (Enraged ? 3 : 1));
        Events.Add(new(Sound.Hit, enemy.Position));
    }
}
