using System.Numerics;
using GruntWork.Core;

namespace GruntWork.Tests;

public class ProductionTests
{
    private readonly Siege yard;
    private Worker Grunt => yard.Crew[0];
    private readonly Machine forge, fletcher;
    public ProductionTests()
    {
        var team = new Party();
        team.Join("A");
        yard = new(team, Mode.Endless, false, 22);
        forge = yard.Machines[0];
        fletcher = yard.Machines[1];
        foreach (var machine in yard.Machines) Array.Clear(machine.Stock);
    }
    private void Wait(int ticks)
    {
        for (int t = 0; t < ticks; t++) yard.Tick(_ => default);
    }
    private void Visit(Job job, Item item, int ticks = 1)
    {
        Grunt.Position = yard.Pads.First(p => p.Job == job && p.Item == item).At;
        Wait(ticks);
    }
    [Theory]
    [InlineData(Keep.Mudwall)]
    [InlineData(Keep.Frostfang)]
    [InlineData(Keep.Bogkeep)]
    public void LaneBetweenWoodAndTarIsClearOfGathering(Keep map)
    {
        var team = new Party();
        team.Join("A");
        var world = new Siege(team, Mode.Practice, false, 22, map);
        var wood = world.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Log);
        var tar = world.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Tar);
        var worker = world.Crew.Single();
        worker.Position = (wood.At + tar.At) / 2;
        world.Tick(_ => default);
        Assert.Null(worker.Focus);
    }

    [Theory]
    [InlineData(Item.Log, Keep.Mudwall, 1)]
    [InlineData(Item.Ore, Keep.Mudwall, -1)]
    [InlineData(Item.Log, Keep.Frostfang, -1)]
    [InlineData(Item.Ore, Keep.Frostfang, 1)]
    [InlineData(Item.Tar, Keep.Mudwall, 1)]
    [InlineData(Item.Tar, Keep.Frostfang, -1)]
    public void GatherStartsAndStopsAtThePaintedEdge(Item item, Keep map, int inward)
    {
        var team = new Party();
        team.Join("A");
        var world = new Siege(team, Mode.Practice, false, 22, map);
        var worker = world.Crew[0];
        var pad = world.Pads.Single(p => p.Job == Job.Gather && p.Item == item);
        int edge = item == Item.Tar ? 74 : 80;
        worker.Position = pad.At + new Vector2(inward * edge, 0);
        world.Tick(_ => default);
        Assert.Same(pad, worker.Focus);
        Assert.True(worker.Progress > 0);
        worker.Position += Vector2.UnitX * inward;
        world.Tick(_ => default);
        Assert.Null(worker.Focus);
        Assert.Equal(0, worker.Progress);
    }

    [Theory]
    [InlineData(Keep.Mudwall)]
    [InlineData(Keep.Frostfang)]
    [InlineData(Keep.Bogkeep)]
    public void TarGatheringCoversTheVatButStopsBehindIt(Keep map)
    {
        var team = new Party();
        team.Join("A");
        var world = new Siege(team, Mode.Practice, false, 22, map);
        var worker = world.Crew.Single();
        var vat = world.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Tar);
        Assert.False(vat.CanGatherAt(vat.At + new Vector2(0, -103)));
        Assert.True(vat.CanGatherAt(vat.At + new Vector2(0, -102)));
        worker.Position = vat.At + new Vector2(-65, -55);
        world.Tick(_ => default);
        Assert.Same(vat, worker.Focus);
        worker.Position = vat.At + new Vector2(65, -55);
        for (int i = 1; i < 38; i++) world.Tick(_ => default);
        Assert.Equal(Item.Tar, worker.Cargo);
    }

    [Theory]
    [InlineData(Item.Log, 1)]
    [InlineData(Item.Ore, -1)]
    public void GatherAcrossPileAndFarSideOfProp(Item item, int inward)
    {
        var pad = yard.Pads.Single(p => p.Job == Job.Gather && p.Item == item);
        Grunt.Position = pad.At + new Vector2(-13 * inward, -52);
        Wait(1);
        Assert.Same(pad, Grunt.Focus);
        Grunt.Position = pad.At + new Vector2(68 * inward, -9);
        Wait(37);
        Assert.Equal(item, Grunt.Cargo);
    }

    [Fact]
    public void MineToOpeningVolley()
    {
        Visit(Job.Gather, Item.Ore, 76);
        Assert.Equal(2, Grunt.Count);
        Visit(Job.Input, Item.Ore);
        Assert.Equal(2, forge.Stock[(int)Item.Ore]);
        Wait(150);
        Visit(Job.Output, Item.Iron, 13);
        Assert.Equal(Item.Iron, Grunt.Cargo);
        Visit(Job.Input, Item.Log);
        Visit(Job.Gather, Item.Log, 38);
        Visit(Job.Input, Item.Log);
        Wait(150);
        Assert.Equal(0, fletcher.Stock[(int)Item.Log]);
        Assert.Equal(0, fletcher.Stock[(int)Item.Iron]);
        Visit(Job.Output, Item.Arrows, 13);
        Assert.Equal(2, Grunt.Count);
        Visit(Job.Tower, Item.Arrows);
        Assert.Equal(2, yard.Towers[0].Charge);
        Wait(-yard.Clock);
        Assert.Contains(yard.Events, e => e.Sound == Sound.Volley);
        Assert.Equal(0, yard.Towers[0].Charge);
        Assert.Equal(12, yard.Towers[0].Ammo);
    }
    [Fact]
    public void PartialAndFull()
    {
        Visit(Job.Gather, Item.Ore, 76);
        forge.Stock[(int)Item.Ore] = yard.Capacity - 1;
        forge.Stock[(int)Item.Iron] = yard.Capacity;
        Visit(Job.Input, Item.Ore, 300);
        Assert.Equal(1, Grunt.Count);
        Assert.Equal(yard.Capacity, forge.Stock[(int)Item.Ore]);
        Assert.Equal(0, forge.Progress);
        Visit(Job.Output, Item.Iron, 30);
        Assert.Equal(1, yard.Reserve[(int)Item.Ore]);
        Assert.Equal(2, Grunt.Count);
        Visit(Job.Gather, Item.Log, 56);
        Assert.Equal(2, yard.Reserve[(int)Item.Iron]);
        forge.Stock[(int)Item.Iron] = yard.Capacity;
        Visit(Job.Output, Item.Iron, 90);
        Assert.Equal(2, Grunt.Count);
        Assert.Equal(yard.Capacity, forge.Stock[(int)Item.Iron]);
        Assert.Equal(0, yard.Reserve[(int)Item.Iron]);
    }
    [Fact]
    public void MovingThroughStockPreservesCargo()
    {
        Visit(Job.Gather, Item.Log, 38);
        forge.Stock[(int)Item.Iron] = 3;
        Grunt.Position = new(707, 566);
        for (int i = 0; i < 16; i++) yard.Tick(_ => new(Vector2.UnitX, 0, 0, false, false, false));
        Assert.Equal(Item.Log, Grunt.Cargo);
    }
    [Fact]
    public void LastBundleClaimedOnce()
    {
        yard.Add(new(1, "B"));
        fletcher.Stock[(int)Item.Arrows] = 1;
        foreach (var w in yard.Crew) w.Position = yard.Pads.Single(p => p.Job == Job.Output && p.Item == Item.Arrows).At;
        Wait(80);
        Assert.Equal(1, yard.Crew.Sum(w => w.Count));
        Assert.Equal(0, fletcher.Stock[(int)Item.Arrows]);
    }
    [Fact]
    public void StandingByForgeDoesNotChangeRate()
    {
        forge.Stock[(int)Item.Ore] = 1;
        Wait(10);
        float passive = forge.Progress;
        Grunt.Position = forge.Building.Position + new Vector2(0, 60);
        Wait(10);
        Assert.Equal(passive * 2, forge.Progress, 4);
    }
    [Fact]
    public void IdleLoses()
    {
        Wait(3600);
        Assert.Equal(0, yard.Health);
    }
}
