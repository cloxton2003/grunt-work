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
    public void UnattendedColumnRetreatsWithoutLosingTheFortress()
    {
        Load(Item.Log);
        int clock = yard.Clock, health = yard.Health;
        var start = Worker.Position;
        var road = Depart();
        Wait(6 * Expedition.Interval);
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
        var road = Depart();
        var start = road.Cart;
        Assert.All(road.Escorts, e => Assert.False(e.Deployed));
        Wait(2 * Expedition.Interval);
        Assert.True(road.Cart.Y < start.Y);
        foreach (var escort in road.Escorts)
        {
            Assert.True(escort.Deployed);
            Assert.Equal(20, escort.Barricade);
            Assert.Equal(0, escort.Ammo);
            Deliver(road, escort.Side < 0 ? Item.Log : Item.Kit, escort.Wall);
            Assert.Equal(40, escort.Barricade);
            Deliver(road, Item.Arrows, escort.ArcherAt);
            Assert.Equal(6, escort.Ammo);
        }
        Wait(5 * Expedition.Interval - road.Elapsed);
        foreach (var escort in road.Escorts) Deliver(road, Item.Arrows, escort.ArcherAt);
        Wait(Expedition.Duration - road.Elapsed);
        Assert.Null(yard.Road);
        Assert.Equal(100, road.Integrity);
        Assert.Equal(0, yard.CaravanStock(Item.Arrows));
        Assert.Equal(1, yard.CaravanStock(Item.Kit));
        Assert.Equal(1, yard.CaravanStock(Item.Log));
        Assert.Contains("ROAD CLEAR", yard.Incident);
    }
}
