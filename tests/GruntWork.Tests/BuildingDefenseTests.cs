using GruntWork.Core;
using System.Numerics;

namespace GruntWork.Tests;

public class BuildingDefenseTests
{
    private static Siege Yard(Keep map = Keep.Mudwall)
    {
        var party = new Party();
        party.Join("A");
        return new(party, Mode.Endless, false, 19, map);
    }

    private static void AdvanceTo(Siege world, int clock)
    {
        // Isolate artillery from gate attacks without bypassing the production tick.
        while (world.Clock < clock)
        {
            world.Enemies.Clear();
            world.Tick(_ => default);
            Assert.True(world.Health > 0);
        }
    }

    [Theory]
    [InlineData(Keep.Mudwall)]
    [InlineData(Keep.Frostfang)]
    [InlineData(Keep.Bogkeep)]
    public void WellBlocksMovementButSuppliesWaterAtTheRim(Keep map)
    {
        var world = Yard(map);
        var worker = world.Crew.Single();
        var forge = world.Machines.Single(m => m.Recipe.Product == Item.Iron);
        Assert.True(Vector2.Distance(world.Well, forge.Building.Position) > 300);
        worker.Position = world.Well + new Vector2(0, 100);
        for (int i = 0; i < 40; i++)
            world.Tick(_ => new(-Vector2.UnitY, 0, 0, false, false, false));

        Assert.Equal(world.Well.Y + Siege.WellRadius, worker.Position.Y);
        Assert.False(worker.HasWater);
        world.Tick(_ => default);
        Assert.True(worker.HasWater);
        Assert.Single(world.Events, e => e.Sound == Sound.Scoop);
        world.Tick(_ => default);
        Assert.DoesNotContain(world.Events, e => e.Sound == Sound.Scoop);
    }

    [Fact]
    public void WellSuppliesOneInstantQuenchWithoutReplacingCargo()
    {
        var world = Yard();
        var worker = world.Crew.Single();
        worker.Position = world.Well;
        worker.Cargo = Item.Log;
        worker.Count = 2;
        AdvanceTo(world, 10 * Siege.TickRate);
        Assert.True(worker.HasWater);
        var tower = Assert.Single(world.Towers, t => t.Building.Damaged);
        Assert.True(tower.Building.Burning);
        Assert.False(tower.Building.NeedsKit);
        worker.Position = tower.Building.Position;
        world.Tick(_ => default);
        Assert.False(worker.HasWater);
        Assert.False(tower.Building.Damaged);
        Assert.Equal(Item.Log, worker.Cargo);
        Assert.Equal(2, worker.Count);
        Assert.Contains(world.Events, fx => fx.Sound == Sound.Quench);
    }

    [Fact]
    public void ArrowsLandAfterWarningAndDamagePersistsUntilRepaired()
    {
        var world = Yard();
        AdvanceTo(world, 8 * Siege.TickRate);
        var shot = Assert.IsType<IncomingShot>(world.Incoming);
        Assert.Equal(Missile.Arrow, shot.Kind);
        var tower = Assert.Single(world.Towers, t => t.Building == shot.Target);
        AdvanceTo(world, shot.Launch + shot.Flight - 1);
        Assert.False(shot.Target.Damaged);
        world.Tick(_ => default);
        Assert.Null(world.Incoming);
        Assert.Equal(Building.Full / 2, shot.Target.Integrity);
        Assert.Contains(world.Events, fx => fx.Sound == Sound.Impact && fx.Position == shot.Target.Position);

        world.Next();
        Assert.Equal(Building.Full / 2, tower.Building.Integrity);
        AdvanceTo(world, 42 * Siege.TickRate);
        Assert.True(tower.Building.Disabled);
        tower.Load(24, 0);
        world.Enemies.Add(new(Foe.Knight, tower.Side * 120, 12, 0, 1));
        world.Tick(_ => default);
        Assert.Equal(1, tower.Charge);
        var worker = world.Crew.Single();
        worker.Position = tower.Building.Position;
        worker.Cargo = Item.Kit;
        worker.Count = 2;
        for (int i = 0; i < Building.Full + 1; i++) world.Tick(_ => default);
        Assert.Equal(0, tower.Building.Integrity);
        Assert.True(tower.Building.Disabled);
        Assert.Null(worker.Repairing);
        Assert.DoesNotContain(world.Events, fx => fx.Sound == Sound.Splash);

        worker.Position = world.Well + new Vector2(0, Siege.WellRadius);
        world.Tick(_ => default);
        worker.Position = tower.Building.Position;
        world.Tick(_ => default);
        Assert.False(worker.HasWater);
        Assert.Contains(world.Events, fx => fx.Sound == Sound.Splash && fx.OperatorSeat == 0);
        Assert.Contains(world.Events, fx => fx.Sound == Sound.Quench);
        Assert.False(tower.Building.Damaged);
        Assert.False(tower.Building.Disabled);
        Assert.Equal(0, tower.Charge);
        Assert.Equal(Item.Kit, worker.Cargo);
        Assert.Equal(2, worker.Count);
    }

    [Theory]
    [InlineData(Keep.Mudwall)]
    [InlineData(Keep.Frostfang)]
    [InlineData(Keep.Bogkeep)]
    public void BoulderSlowsWorkshopUntilAWorkerBringsAKit(Keep map)
    {
        var world = Yard(map);
        world.Next();
        AdvanceTo(world, 24 * Siege.TickRate);
        var shot = Assert.IsType<IncomingShot>(world.Incoming);
        Assert.Equal(Missile.Boulder, shot.Kind);
        var machine = Assert.Single(world.Machines, m => m.Building == shot.Target);
        Assert.True(machine.Recipe.Wave <= world.Wave);
        var repairPosition = shot.Target.Position + new System.Numerics.Vector2(0, 60);
        AdvanceTo(world, shot.Launch + shot.Flight - 1);
        var worker = world.Crew.Single();
        worker.Position = repairPosition;
        world.Tick(_ => default);
        Assert.False(shot.Target.Burning);
        Assert.True(shot.Target.NeedsKit);
        Assert.False(shot.Target.Disabled);
        Assert.True(worker.Stumble > 0);
        Assert.Equal(shot.Target.Position, world.Impact);
        worker.Position = new(60, 290);
        AdvanceTo(world, world.Clock + 6 * Siege.TickRate);
        Assert.Equal(0, world.ImpactTicks);
        Assert.Equal(Building.Full / 2, shot.Target.Integrity);
        worker.Position = world.Well;
        world.Tick(_ => default);
        Array.Clear(machine.Stock);
        machine.Stock[(int)machine.Recipe.First] = 1;
        if (machine.Recipe.Second != Item.None) machine.Stock[(int)machine.Recipe.Second] = 1;
        machine.Progress = 0;
        worker.Position = repairPosition;
        world.Tick(_ => default);
        float damagedRate = machine.Progress;
        Assert.True(damagedRate > 0);
        Assert.True(worker.HasWater);
        Assert.True(shot.Target.NeedsKit);
        Assert.DoesNotContain(world.Events, fx => fx.Sound == Sound.Quench);

        worker.Cargo = Item.Kit;
        worker.Count = 2;
        world.Tick(_ => default);
        Assert.True(worker.HasWater);
        Assert.Equal(1, worker.Count);
        Assert.Equal(Item.Kit, worker.Cargo);
        Assert.Same(shot.Target, worker.Repairing);
        Assert.Contains(world.Events, fx => fx.Sound == Sound.Hammer);
        Assert.False(shot.Target.Damaged);
        Assert.Equal(damagedRate * 3, machine.Progress, 6);
    }

    [Fact]
    public void OneStopRepairsOnlyTheCloserSiteWhenGateAndRackOverlap()
    {
        var world = Yard();
        var rack = world.Machines.Single(m => m.Recipe.Product == Item.Arrows).Building;
        // Each strike picks an undamaged workshop. Leave all four unrepaired.
        for (int wave = 2; wave <= 5; wave++)
        {
            world.Next();
            AdvanceTo(world, 27 * Siege.TickRate);
        }
        Assert.True(rack.NeedsKit);
        world.Health = 100;
        var worker = world.Crew.Single();
        var gate = world.Pads.Single(p => p.Job == Job.Gate);
        worker.Cargo = Item.Kit;
        worker.Count = 2;
        worker.Position = gate.At + new Vector2(120, 0);
        world.Tick(_ => new(default, 0, 0, true, false, false));
        Assert.Empty(world.Throws);
        Assert.Equal(2, worker.Count);

        worker.Position = gate.At + new Vector2(0, 63);
        AdvanceTo(world, world.Clock + 30);
        Assert.False(rack.Damaged);
        Assert.Equal(100, world.Health);
        Assert.Equal(1, worker.Count);

        world.Tick(_ => new(-Vector2.UnitY, 0, 0, false, false, false));
        world.Tick(_ => default);
        Assert.Equal(130, world.Health);
        Assert.Equal(Item.None, worker.Cargo);
    }

    [Fact]
    public void BandRequiresContinuousStopAndCanRallyOncePerWave()
    {
        var world = Yard();
        var worker = world.Crew.Single();
        worker.Position = world.Band;
        Assert.False(world.BandOccupied);
        AdvanceTo(world, 0);
        Assert.Equal(0, world.RallyCharge);
        AdvanceTo(world, 50);
        Assert.True(world.BandOccupied);
        Assert.Same(worker, world.Drummer);
        int hits = 0;
        for (int tick = 0; tick < Siege.DrumInterval; tick++)
        {
            world.Tick(_ => default);
            hits += world.Events.Count(cue => cue.Sound == Sound.Drum && cue.Position == world.Band);
        }
        Assert.Equal(1, hits);
        worker.Position = new(640, 490);
        world.Tick(_ => default);
        Assert.Null(world.Drummer);
        Assert.DoesNotContain(world.Events, cue => cue.Sound == Sound.Drum);
        Assert.False(world.BandOccupied);
        Assert.Equal(0, world.RallyCharge);
        worker.Position = world.Band;
        AdvanceTo(world, world.Clock + Siege.RallyCost);
        Assert.Equal(10 * Siege.TickRate, world.RallyTicks);
        Assert.False(world.BandOccupied);
        AdvanceTo(world, world.Clock + 13 * Siege.TickRate);
        Assert.Equal(0, world.RallyTicks);
        Assert.False(world.BandOccupied);
        Assert.Equal(0, world.DrumPhase);
        world.Next();
        Assert.Equal(0, world.RallyCharge);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void RallyCancelsEnemyDrumsOnlyWhileActive(int side)
    {
        var world = Yard();
        var worker = world.Crew.Single();
        worker.Position = world.Band;
        AdvanceTo(world, Siege.RallyCost - 1);
        var drummer = new Enemy(Foe.Drummer, side * 180, 3, 0, 3);
        var knight = new Enemy(Foe.Knight, side * 130, 3, .001f, 5);
        world.Enemies.AddRange([drummer, knight]);
        world.Tick(_ => default);
        Assert.Equal(knight.Speed, knight.Distance);
        Assert.DoesNotContain(world.Events, cue => cue.Sound == Sound.Drum && cue.Position == drummer.Position);

        AdvanceTo(world, world.Clock + world.RallyTicks - 1);
        knight.Distance = 0;
        world.Enemies.AddRange([drummer, knight]);
        world.Tick(_ => default);
        Assert.Equal(0, world.RallyTicks);
        Assert.Equal(knight.Speed * 1.4f, knight.Distance);
        Assert.Contains(world.Events, cue => cue.Sound == Sound.Drum && cue.Position == drummer.Position);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyAnAcceptedDeliveryCanSaveTheLastRallyTick(bool thrown)
    {
        var world = Yard();
        var worker = world.Crew.Single();
        worker.Position = world.Band;
        AdvanceTo(world, Siege.RallyCost + Siege.RallyDuration - 2);
        var tower = world.Tower(-1);
        tower.Ammo = world.Magazine;
        tower.Charge = 4;
        worker.Position = Archer.Dock(-1);
        worker.Cargo = Item.Arrows;
        worker.Count = 1;
        world.Tick(_ => default);
        Assert.Equal(1, world.RallyTicks);
        Assert.False(tower.ExtendedRally);

        tower.Ammo--;
        if (thrown) worker.Position += new Vector2(0, 120);
        world.Tick(_ => new(default, 0, 0, thrown, false, false));
        Assert.True(tower.ExtendedRally);
        Assert.Equal(3 * Siege.TickRate, world.RallyTicks);
        Assert.Equal("RALLY +3S!", worker.Notice);
        AdvanceTo(world, world.Clock + world.RallyTicks);
        worker.Position = Archer.Dock(1);
        worker.Cargo = Item.Arrows;
        worker.Count = 1;
        world.Tick(_ => default);
        Assert.Equal(0, world.RallyTicks);
        Assert.False(world.Tower(1).ExtendedRally);
    }
}
