using GruntWork.Core;
using System.Numerics;

namespace GruntWork.Tests;

public class SiegeTests
{
    private static Siege Yard(int wave = 1, Keep map = Keep.Mudwall)
    {
        var team = new Party();
        team.Join("pad");
        var siege = new Siege(team, Mode.Full, false, 9, map);
        while (siege.Wave < wave) siege.Next();
        return siege;
    }

    private static void Wait(Siege world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Tick(_ => default);
    }

    private static Siege Battle()
    {
        var world = Yard(7);
        Wait(world, -world.Clock);
        world.Enemies.Clear();
        return world;
    }

    private static void Load(Siege world, int amount)
    {
        var worker = world.Crew.Single();
        worker.Position = world.Catapult.At;
        worker.Cargo = Item.Ore;
        worker.Count = amount;
        Wait(world, 1);
    }

    [Theory]
    [InlineData(Keep.Mudwall)]
    [InlineData(Keep.Frostfang)]
    [InlineData(Keep.Bogkeep)]
    public void CatapultTakesOnlyRawOreAndKeepsOverflowInHand(Keep map)
    {
        var world = Yard(3, map);
        var pad = world.Catapult;
        Assert.False(world.Accepts(pad, Item.Ore));
        world.Next();
        Assert.True(world.Accepts(pad, Item.Ore));
        Assert.False(world.Accepts(pad, Item.Iron));
        var miner = world.Crew.Single();
        var mine = world.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Ore);
        miner.Position = mine.At;
        Wait(world, 76);
        Assert.Equal(2, miner.Count);
        for (int tick = 0; tick < 90 && miner.Count > 0; tick++)
            world.Tick(_ => new(-Vector2.UnitY, 0, 0, false, false, false));
        Assert.Equal(2, world.Stones);
        Load(world, 1);
        miner.Position = pad.At + new Vector2(0, 156);
        miner.Cargo = Item.Ore;
        miner.Count = 2;
        world.Tick(_ => new(-Vector2.UnitY, 0, 0, true, false, false));
        Assert.Equal(Siege.StoneCapacity, world.Stones);
        Assert.Equal(world.Stones, miner.StonesLoaded);
        Assert.Equal(1, miner.Count);
        Assert.Equal(Item.Ore, miner.Cargo);
        Assert.False(world.Accepts(pad, Item.Ore));
        Assert.Contains(world.Throws, t => t.To == pad.At && t.Item == Item.Ore && t.Age == 0);
        world.Next();
        Assert.Equal(Siege.StoneCapacity, world.Stones);
    }

    [Fact]
    public void LivingFurnaceCanStillMineAndDeliverRawOreWithoutDuplicatingIron()
    {
        var world = Yard(4);
        var worker = world.Crew.Single();
        foreach (var skill in new[] { Perk.Furnace, Perk.Smelt, Perk.Echo })
            worker.Skills[(int)skill] = 1;
        var mine = world.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Ore);
        worker.Position = mine.At - new Vector2(0, 70);
        Wait(world, 250);
        Assert.Equal(Item.Ore, worker.Cargo);
        Assert.Equal(2, worker.Count);
        worker.Position = world.Catapult.At;
        Wait(world, 1);
        Assert.Equal(2, world.Stones);
        Assert.Equal(0, world.Reserve[(int)Item.Iron]);
    }

    [Fact]
    public void LegacyShakePreferenceAndSettingsCycleRemainCompatible()
    {
        var settings = System.Text.Json.JsonSerializer.Deserialize<Preferences>(
            """{"Version":1,"Profiles":[],"Shake":false}""");
        Assert.NotNull(settings);
        Assert.Equal(0, settings.ShakeLevel);
        var game = new Session(settings);
        void Tap(Vector2 direction, bool accept = false)
        {
            game.Tick([new("pad", "pad", direction, accept)]);
            game.Tick([new("pad", "pad", default)]);
        }
        for (int i = 0; i < 5; i++) Tap(Vector2.UnitY);
        Tap(default, true);
        Assert.Equal(Page.Settings, game.Page);
        for (int i = 0; i < 4; i++) Tap(Vector2.UnitY);
        for (int level = 1; level <= 3; level++)
        {
            Tap(Vector2.UnitX);
            Assert.Equal(level % 3, settings.ShakeLevel);
        }
        Tap(-Vector2.UnitX);
        Assert.Equal(2, settings.ShakeLevel);
    }

    [Fact]
    public void OreWaitsForArmourThenArrowsFinishTheExposedTarget()
    {
        var world = Battle();
        world.Enemies.Add(new(Foe.Knight, -120, 3, 0, 5));
        Load(world, 2);
        Assert.Null(world.StoneTarget);
        var infantry = new Enemy(Foe.Infantry, 130, 6, 0, 11);
        world.Enemies.Add(infantry);
        var tower = world.Tower(1);
        tower.Ammo = 1;
        Wait(world, 1);
        Assert.Same(infantry, world.StoneTarget);
        Assert.Equal(1, world.Stones);
        Assert.Contains(world.Events, e => e.Sound == Sound.Launch);
        Wait(world, Siege.StoneFlight - 1);
        Assert.True(infantry.Plates > 0);
        Assert.Equal(6, infantry.Life);
        Assert.Equal(1, tower.Ammo);
        Wait(world, 1);
        Assert.Equal(0, infantry.Plates);
        Assert.Equal(1, infantry.Life);
        Assert.Equal(0, tower.Ammo);
        Assert.Contains(world.Events, e => e.Sound == Sound.Shatter);
        Wait(world, Siege.ArrowFlight);
        Assert.DoesNotContain(infantry, world.Enemies);
        Assert.Single(world.Enemies);
    }

    [Fact]
    public void ShieldScreensItsOwnRankUntilThePlatesFall()
    {
        var world = Battle();
        var guard = new Enemy(Foe.Shield, 120, 4, 0, 7) { Distance = .6f };
        var hound = new Enemy(Foe.Hound, 160, 2, 0, 4) { Distance = .5f };
        world.Enemies.AddRange([guard, hound]);
        var tower = world.Tower(1);
        tower.Ammo = 1;
        Wait(world, Siege.ArrowFlight + 1);
        Assert.Equal(3.5f, guard.Life);
        Assert.Equal(2, guard.Plates);
        Assert.Equal(2, hound.Life);
        tower.Load(world.Magazine, 1);
        Wait(world, Siege.ArrowFlight + 1);
        Assert.DoesNotContain(hound, world.Enemies);
        Assert.Equal(0, guard.Plates);
    }

    [Fact]
    public void DrummerHastensOnlyItsFlankAndOilHitsTheWholeRank()
    {
        var world = Battle();
        var drummer = new Enemy(Foe.Drummer, -180, 3, 0, 3);
        var left = new Enemy(Foe.Knight, -130, 3, .01f, 5);
        var right = new Enemy(Foe.Knight, 130, 3, .01f, 5);
        world.Enemies.AddRange([drummer, left, right]);
        Wait(world, 1);
        Assert.True(left.Distance > right.Distance);
        Assert.Equal(right.Speed, right.Distance);
        var giant = new Enemy(Foe.Giant, -160, 14, 0, 24);
        world.Enemies.Add(giant);
        foreach (var unit in world.Enemies) unit.Distance = .8f;
        world.Traps.Enqueue(0);
        Wait(world, 1);
        Assert.Same(giant, Assert.Single(world.Enemies));
        Assert.Equal(12, giant.Life);
        Load(world, 1);
        Wait(world, Siege.StoneFlight);
        Assert.DoesNotContain(giant, world.Enemies);
    }

    [Fact]
    public void SiegeEngineerBuildsOneEngineAndOreCanPreventItsFirstShot()
    {
        var world = Battle();
        var builder = new Enemy(Foe.Engineer, 120, 4, .001f, 3) { Distance = .34f };
        world.Enemies.Add(builder);
        Wait(world, builder.Windup);
        var engine = Assert.Single(world.Enemies, e => e.Type == Foe.Engine);
        Assert.False(engine.Boss);
        Assert.Equal(0, engine.Attack);
        Assert.False(builder.Ranged);
        Load(world, 1);
        Assert.Same(engine, world.StoneTarget);
        Wait(world, engine.Windup);
        Assert.DoesNotContain(engine, world.Enemies);
        Assert.Null(world.Incoming);
        Assert.Equal(1, builder.Hits);
    }

    [Fact]
    public void StoppingSpecialistsPreventsTheLaterScriptedBombardment()
    {
        var world = Yard(9);
        for (int tick = 0; tick < Siege.Duration + 600 && !world.Cleared; tick++)
        {
            world.Enemies.Clear();
            world.Tick(_ => default);
            Assert.Null(world.Incoming);
        }
        Assert.True(world.Cleared);
        Assert.All(world.Towers, tower => Assert.False(tower.Building.Damaged));
        Assert.All(world.Machines, machine => Assert.False(machine.Building.Damaged));
    }

    [Fact]
    public void GiantImpactStaggersOnlyTheCrewAtTheGate()
    {
        var world = Battle();
        world.Add(new Seat(1, "other"));
        world.Crew[0].Position = world.Pads.Single(p => p.Job == Job.Gate).At;
        var giant = new Enemy(Foe.Giant, 135, 14, 0, 24) { Distance = 1 };
        giant.Attack = giant.Windup - 1;
        world.Enemies.Add(giant);
        Wait(world, 1);
        Assert.True(world.Crew[0].Stumble > 0);
        Assert.Equal(0, world.Crew[1].Stumble);
        Assert.Equal(world.MaxHealth - giant.Damage, world.Health);
    }

    [Fact]
    public void RangedShotsQueueWithoutOverwritingAndKeepTheirLaunchPositions()
    {
        var world = Battle();
        var archer = new Enemy(Foe.FireArcher, 150, 3, .001f, 4) { Distance = .34f };
        var engine = new Enemy(Foe.Engine, -130, 9, 0, 0) { Distance = .34f };
        archer.Attack = archer.Windup - 1;
        engine.Attack = engine.Windup - 1;
        world.Enemies.AddRange([archer, engine]);
        Wait(world, 1);
        var fire = Assert.IsType<IncomingShot>(world.Incoming);
        Assert.Equal(archer.Position, fire.Origin);
        Assert.Same(world.Tower(1).Building, fire.Target);
        Wait(world, fire.Flight - 1);
        Assert.Same(fire, world.Incoming);
        Assert.False(fire.Target.Burning);
        Wait(world, 1);
        Assert.True(fire.Target.Burning);
        var stone = Assert.IsType<IncomingShot>(world.Incoming);
        Assert.Equal(Missile.Boulder, stone.Kind);
        Assert.Equal(engine.Position, stone.Origin);
    }

    [Theory]
    [InlineData(Foe.Ram, 36)]
    [InlineData(Foe.Troll, 24)]
    [InlineData(Foe.Captain, 30)]
    [InlineData(Foe.King, 18)]
    public void BossPhaseGivesTheFullWarningBeforeItsDistinctAttack(Foe type, int hit)
    {
        var world = Battle();
        var boss = new Enemy(type, 0, 90, 0, 20) { Life = 45 };
        world.Enemies.Add(boss);
        Wait(world, 1);
        Assert.Equal(1, boss.Phase);
        Assert.Equal(Enemy.SpecialWindup, boss.SpecialTicks);
        Assert.NotEmpty(boss.Intent);
        Wait(world, Enemy.SpecialWindup - 1);
        Assert.Equal(world.MaxHealth, world.Health);
        Wait(world, 1);
        Assert.Equal(world.MaxHealth - hit, world.Health);
        if (type == Foe.Troll) Assert.True(world.Machines[0].Jammed > 0);
        if (type != Foe.King) return;
        Assert.Equal(Missile.Arrow, world.Incoming?.Kind);
        boss.Life = 30;
        Wait(world, Enemy.SpecialWindup + 1);
        Assert.Equal(2, boss.Phase);
        Assert.Equal(world.MaxHealth - hit - 40, world.Health);
        Assert.True(world.Machines[1].Jammed > 0);
    }

    [Fact]
    public void SpecialTakesPriorityOverAnEngineAndCanBeInterrupted()
    {
        var world = Battle();
        var boss = new Enemy(Foe.Troll, 0, 50, 0, 14) { Life = 24 };
        world.Enemies.AddRange([new(Foe.Engine, 150, 9, 0, 0), boss]);
        Load(world, 1);
        Assert.Same(boss, world.StoneTarget);
        Wait(world, Siege.StoneFlight);
        Assert.Equal(0, boss.SpecialTicks);
        Wait(world, Enemy.SpecialWindup);
        Assert.Equal(world.MaxHealth, world.Health);
        Assert.Equal(0, world.Machines[0].Jammed);
    }

    [Fact]
    public void HordeBreakLeavesTimeToRestockWithoutLosingScheduledGroups()
    {
        var world = Yard(11);
        int groups = 0, rest = 0;
        for (int tick = 0; tick < Siege.Duration + 600 && !world.Cleared; tick++)
        {
            world.Enemies.Clear();
            Wait(world, 1);
            if (world.Regrouping) rest++;
            if (world.Enemies.Count > 0) groups++;
        }
        Assert.True(world.Cleared);
        Assert.True(rest >= 6 * Siege.TickRate);
        Assert.Equal(world.Plan.Groups, groups);
    }
}
