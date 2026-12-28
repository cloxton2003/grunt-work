using GruntWork.Core;
using System.Numerics;

namespace GruntWork.Tests;

public class ExpeditionTests
{
    private readonly Siege yard;
    private Worker Worker => yard.Crew[0];

    public ExpeditionTests()
    {
        var party = new Party();
        party.Join("pad");
        yard = new(party, Mode.Practice, false, 17);
        Worker.Position = yard.Pads.Single(p => p.Job == Job.Caravan).At;
    }

    private void Wait(int ticks)
    {
        for (int i = 0; i < ticks; i++) yard.Tick(_ => default);
    }

    private Expedition Depart()
    {
        yard.Tick(_ => new(default, 0, 0, true, false, false));
        return Assert.IsType<Expedition>(yard.Road);
    }

    private void Load(Item item)
    {
        Worker.Cargo = item;
        Worker.Count = 2;
        Wait(1);
        Assert.Null(yard.Road);
    }

    private void Deliver(Expedition road, Item item, Vector2 destination)
    {
        Worker.Position = road.Supply(item);
        Wait(14);
        Assert.Equal(item, Worker.Cargo);
        Worker.Position = destination;
        Wait(1);
        Assert.Equal(Item.None, Worker.Cargo);
    }

    [Fact]
    public void ArrowStockIsTakenFromTheWagonNotTheOldGroundPanel()
    {
        for (int i = 0; i < 12; i++) Load(Item.Arrows);
        Assert.Equal(24, yard.CaravanStock(Item.Arrows));
        Assert.False(yard.Accepts(yard.Pads.Single(p => p.Job == Job.Caravan), Item.Arrows));
        var road = Depart();
        Worker.Position = road.Cart + new Vector2(0, 90);
        Wait(14);
        Assert.Equal(Item.None, Worker.Cargo);
        Worker.Position = road.Cart;
        Wait(14);
        Assert.Equal(Item.Arrows, Worker.Cargo);
        Assert.Equal(23, yard.CaravanStock(Item.Arrows));
        yard.Tick(_ => new(default, 0, 0, true, false, false));
        Wait(20);
        Assert.Equal(Item.None, Worker.Cargo);
        Assert.Equal(24, yard.CaravanStock(Item.Arrows));
        yard.Tick(_ => new(Vector2.UnitX, 1, 0, false, false, false));
        Wait(14);
        Assert.Equal(Item.Arrows, Worker.Cargo);
    }

    [Fact]
    public void LargeCrewFacesMixedPacksAndAlternatingLateRushes()
    {
        for (int i = 1; i < 5; i++) yard.Add(new(i, $"pad{i}"));
        Load(Item.Arrows);
        Load(Item.Arrows);
        Load(Item.Arrows);
        Load(Item.Arrows);
        var road = Depart();
        Wait(1);
        foreach (var escort in road.Escorts)
            Assert.Equal(new[] { Foe.Knight, Foe.Hound, Foe.Shield }, escort.Raiders.Select(r => r.Type));
        for (int wave = 1; wave <= 5; wave++)
        {
            Wait(wave * Expedition.Interval + 1 - road.Elapsed);
            if (wave == 4) Assert.Equal(new[] { 3, 4 }, road.Escorts.Select(e => e.Raiders.Count));
            if (wave == 5) Assert.Equal(new[] { 4, 3 }, road.Escorts.Select(e => e.Raiders.Count));
            foreach (var escort in road.Escorts.Where(e => e.Ammo <= 2))
                Deliver(road, Item.Arrows, escort.ArcherAt);
        }
        Assert.Equal(100, road.Integrity);
    }

    [Fact]
    public void LumberStaysPackedUntilThereIsWorkAndPickupRequiresAFullStop()
    {
        Load(Item.Log);
        var road = Depart();
        Worker.Position = road.Supply(Item.Log);
        while (!road.CanTake(Item.Log) && road.Elapsed < 2 * Expedition.Interval) Wait(1);
        Assert.Equal(2, yard.CaravanStock(Item.Log));
        Assert.Equal(0, Worker.Progress);
        Assert.True(road.CanTake(Item.Log));
        Wait(6);
        Assert.True(Worker.Progress > 0);
        yard.Tick(_ => new(Vector2.UnitX, 1, 0, false, false, false));
        Assert.Equal(0, Worker.Progress);
        Wait(6);
        Assert.Equal(Item.None, Worker.Cargo);
        Wait(14);
        Assert.Equal(Item.Log, Worker.Cargo);
        Assert.Equal(1, yard.CaravanStock(Item.Log));
    }

    [Fact]
    public void RestoringTheLastBrokenSectionLeavesRemainingStockPacked()
    {
        Load(Item.Arrows);
        Load(Item.Kit);
        Load(Item.Log);
        var road = Depart();
        Wait(Expedition.Interval);
        foreach (var escort in road.Escorts) Deliver(road, Item.Arrows, escort.ArcherAt);
        Wait(2 * Expedition.Interval - road.Elapsed);
        Assert.All(road.Escorts, e => Assert.Equal(Escort.WallStrength, e.Barricade));
        Assert.True(road.CanTake(Item.Log));
        Deliver(road, Item.Kit, road.Escorts[0].RoadsideAt);
        Assert.False(road.CanTake(Item.Log));
        Assert.False(road.CanTake(Item.Kit));
        Assert.Equal(1, yard.CaravanStock(Item.Kit));
        Assert.Equal(2, yard.CaravanStock(Item.Log));
    }

    [Theory]
    [InlineData(Item.Log)]
    [InlineData(Item.Kit)]
    public void RoadsideRepairsBlockOneHitInTheirOwnLane(Item item)
    {
        Load(item);
        var road = Depart();
        var left = road.Escorts[0];
        var right = road.Escorts[1];
        Wait(2 * Expedition.Interval);
        Assert.Equal(RoadsideDefense.Broken, left.Roadside);
        Assert.Equal(RoadsideDefense.Absent, right.Roadside);
        Deliver(road, item, left.RoadsideAt);
        Assert.Equal(RoadsideDefense.Ready, left.Roadside);
        Worker.Position = road.Supply(item);
        Wait(14);
        Worker.Position = left.RoadsideAt;
        Wait(3 * Expedition.Interval - road.Elapsed);
        Assert.Equal(item, Worker.Cargo);
        Assert.Equal(RoadsideDefense.Spent, left.Roadside);
        Assert.Equal(0, left.Barricade);
        Assert.Equal(0, right.Barricade);
        Assert.Equal(70, road.Integrity);
        Wait(Expedition.Interval);
        Assert.Equal(0, left.Barricade);
        Assert.Equal(30, road.Integrity);
        Assert.Equal(RoadsideDefense.Broken, right.Roadside);
        Worker.Position = right.RoadsideAt;
        Wait(1);
        Assert.Equal(RoadsideDefense.Ready, right.Roadside);
        Wait(5 * Expedition.Interval - road.Elapsed);
        Assert.Equal(RoadsideDefense.Spent, right.Roadside);
        Assert.Equal(0, road.Integrity);
    }

    [Fact]
    public void UnattendedColumnRetreatsWithoutLosingTheFortress()
    {
        Load(Item.Log);
        int clock = yard.Clock, health = yard.Health;
        var start = Worker.Position;
        var road = Depart();
        for (int i = 0; i < Expedition.Duration && yard.Road != null; i++) Wait(1);
        Assert.Null(yard.Road);
        Assert.Equal(0, road.Integrity);
        Assert.Equal(health, yard.Health);
        Assert.Equal(clock, yard.Clock);
        Assert.Equal(start, Worker.Position);
        Assert.Equal(2, yard.CaravanStock(Item.Log));
        Assert.Contains("RETREAT", yard.Incident);
        Assert.NotSame(road, Depart());
    }

    [Fact]
    public void CrewCanRepairAndResupplyBothMovingLanesToFinish()
    {
        Load(Item.Log);
        Load(Item.Kit);
        Load(Item.Arrows);
        Load(Item.Arrows);
        Load(Item.Arrows);
        var road = Depart();
        var start = road.Cart;
        Assert.All(road.Escorts, e => Assert.False(e.Deployed));
        Wait(2 * Expedition.Interval);
        Assert.True(road.Cart.Y < start.Y);
        foreach (var escort in road.Escorts)
        {
            Assert.True(escort.Deployed);
            Assert.Equal(0, escort.Barricade);
            Assert.Equal(0, escort.Ammo);
            Deliver(road, escort.Side < 0 ? Item.Log : Item.Kit, escort.Wall);
            Assert.Equal(escort.Side < 0 ? 20 : 40, escort.Barricade);
            Deliver(road, Item.Arrows, escort.ArcherAt);
            Assert.Equal(6, escort.Ammo);
        }
        foreach (int wave in new[] { 4, 6 })
        {
            Wait(wave * Expedition.Interval - road.Elapsed);
            foreach (var escort in road.Escorts) Deliver(road, Item.Arrows, escort.ArcherAt);
        }
        Wait(Expedition.Duration - road.Elapsed);
        Assert.Null(yard.Road);
        Assert.Equal(100, road.Integrity);
        Assert.Equal(0, yard.CaravanStock(Item.Arrows));
        Assert.Equal(1, yard.CaravanStock(Item.Kit));
        Assert.Equal(1, yard.CaravanStock(Item.Log));
        Assert.Contains("ROAD CLEAR", yard.Incident);
    }
}
