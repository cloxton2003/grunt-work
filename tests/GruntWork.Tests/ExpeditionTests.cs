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
    public void DepartureSoundsTheHornWithoutAnnouncingAnAttack()
    {
        Depart();
        Assert.Contains(yard.Events, effect => effect.Sound == Sound.Horn);
        Assert.DoesNotContain(yard.Events, effect => effect.Sound == Sound.WaveStart);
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
    public void TreeStopsDistanceButNotCombatAndAwardsBridgeTimberOnlyOnce()
    {
        var road = Depart();
        Wait(Expedition.FirstStop);
        Assert.Equal(RoadStop.Tree, road.Stop);
        var parked = road.Cart;
        Wait(Siege.TickRate);
        Assert.Equal(parked, road.Cart);
        Assert.True(road.Elapsed > road.Distance);
        Assert.Contains(road.Escorts[0].Raiders, r => r.Type == Foe.Hound);
        Worker.Position = road.Tree + new Vector2(-70, 45);
        Wait(19);
        Assert.True(Worker.Stroke > 0);
        yard.Tick(_ => new(Vector2.UnitX, 1, 0, false, false, false));
        Assert.Equal(0, Worker.Progress);
        Wait(38 * road.WorkRequired - 1);
        Assert.Equal(RoadStop.Tree, road.Stop);
        Wait(1);
        Assert.Equal(RoadStop.None, road.Stop);
        Assert.Equal(Expedition.BridgeCost, yard.CaravanStock(Item.Log));
        Wait(40);
        Assert.Equal(Expedition.BridgeCost, yard.CaravanStock(Item.Log));
        Assert.NotEqual(parked, road.Cart);
    }

    [Fact]
    public void UnattendedColumnRetreatsWithoutLosingTheFortress()
    {
        Load(Item.Log);
        int clock = yard.Clock, health = yard.Health;
        var start = Worker.Position;
        var road = Depart();
        for (int i = 0; i < 60 * Siege.TickRate && yard.Road != null; i++) Wait(1);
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
    public void FlankGuardsBraceAndTakeDamageBeforeCartAndKitsRepairTheCart()
    {
        Load(Item.Log);
        Load(Item.Kit);
        var road = Depart();
        var guard = road.Escorts[0];
        var start = guard.GuardAt;
        Assert.False(road.CanTake(Item.Log));
        Wait(Expedition.Interval + 180);
        Assert.True(guard.Braced);
        Assert.NotEqual(start, guard.GuardAt);
        Wait(2 * Expedition.Interval - road.Elapsed);
        Assert.Equal(0, guard.Shield);
        Assert.Equal(100, road.Integrity);
        Deliver(road, Item.Log, guard.GuardAt);
        Assert.Equal(1, guard.Shield);
        Wait(3 * Expedition.Interval - road.Elapsed);
        Assert.Equal(70, road.Integrity);
        Deliver(road, Item.Kit, road.Cart);
        Assert.Equal(100, road.Integrity);
        Assert.Equal(1, Worker.KitsUsed);
        Assert.Equal(1, yard.CaravanStock(Item.Kit));
        Assert.Equal(1, yard.CaravanStock(Item.Log));
    }

    [Fact]
    public void OnlyStoppedRunnersCanTakeRepairStockAndKitsRestoreTheWholeShield()
    {
        Load(Item.Kit);
        var road = Depart();
        Worker.Position = road.Supply(Item.Kit);
        Wait(18);
        Assert.Equal(Item.None, Worker.Cargo);
        Worker.Position = road.Cart + new Vector2(150, 0);
        Wait(2 * Expedition.Interval - road.Elapsed);
        var guard = road.Escorts[1];
        Assert.Equal(0, guard.Shield);
        Worker.Position = road.Supply(Item.Kit);
        Wait(10);
        yard.Tick(_ => new(Vector2.UnitX, 1, 0, false, false, false));
        Wait(6);
        Assert.Equal(Item.None, Worker.Cargo);
        Assert.Equal(2, yard.CaravanStock(Item.Kit));
        Wait(6);
        Assert.Equal(Item.Kit, Worker.Cargo);
        Worker.Position = guard.GuardAt;
        Wait(1);
        Assert.Equal(guard.MaxShield, guard.Shield);
        Assert.Equal(0, road.Escorts[0].Shield);
        Assert.Equal(1, yard.CaravanStock(Item.Kit));
    }

    [Fact]
    public void LargerCrewsFaceMixedDirections()
    {
        for (int i = 1; i < 5; i++) yard.Add(new(i, $"pad{i}"));
        var road = Depart();
        Wait(1);
        foreach (var escort in road.Escorts)
        {
            Assert.Equal(2, escort.Shield);
            Assert.Equal(5, escort.Ammo);
            Assert.Equal(new[] { Foe.Knight, Foe.Hound, Foe.Shield }, escort.Raiders.Select(r => r.Type));
        }
        Assert.Contains(road.Escorts.SelectMany(e => e.Raiders), r => r.Position.Y > road.Cart.Y - 10);
    }

    private Expedition ReachBridge()
    {
        for (int i = 0; i < 4; i++) Load(Item.Arrows);
        var road = Depart();
        bool ambushed = false, vanguard = false;
        for (int i = 0; i < 2400 && road.Stop != RoadStop.Bridge; i++)
        {
            if (road.Stop == RoadStop.Tree) Worker.Position = road.Tree;
            else if (road.CampInReach && road.Camp.Y > 300) Worker.Position = road.Camp;
            else if (Worker.Count == 0) Worker.Position = road.Supply(Item.Arrows);
            else Worker.Position = road.Escorts.OrderBy(e => e.Ammo).First().ArcherAt;
            Wait(1);
            ambushed |= road.Formation == Formation.Ring && road.Escorts.Any(e => e.SniperLife > 0);
            vanguard |= road.Formation == Formation.Vanguard;
        }
        Assert.True(ambushed && vanguard);
        Assert.True(road.Searched);
        Assert.Equal(1, yard.CaravanStock(Item.Kit));
        Assert.Equal(RoadStop.Bridge, road.Stop);
        if (Worker.Count > 0)
        {
            Worker.Position = road.Cart;
            yard.Tick(_ => new(default, 0, 0, true, false, false));
            yard.Tick(_ => new(Vector2.UnitX, 1, 0, false, false, false));
        }
        return road;
    }

    [Fact]
    public void StrandedCrewCanSalvageMissingBridgeTimberAfterACarrierLeaves()
    {
        var helper = new Seat(1, "helper");
        yard.Add(helper);
        var road = ReachBridge();
        Deliver(road, Item.Log, road.Bridge);
        helper.Position = road.Supply(Item.Log);
        Wait(14);
        Assert.Equal(0, yard.CaravanStock(Item.Log));
        Assert.False(yard.NeedsSalvage(road));
        yard.Remove(helper);
        Assert.True(yard.NeedsSalvage(road));
        Worker.Position = road.Salvage;
        Wait(38);
        Assert.Equal(Item.Log, Worker.Cargo);
        Assert.False(yard.NeedsSalvage(road));
        Worker.Position = road.Bridge;
        Wait(1);
        Assert.Equal(RoadStop.None, road.Stop);
    }

    [Fact]
    public void BridgeRequiresTwoDeliveriesAndTravelEndsAtThePassNotATimeout()
    {
        var road = ReachBridge();
        int arrivedAtBridge = road.Elapsed;
        Deliver(road, Item.Log, road.Bridge);
        Assert.Equal(1, road.Planks);
        Assert.Equal(Expedition.Crossing, road.Distance);
        Deliver(road, Item.Log, road.Bridge);
        Assert.Equal(0, yard.CaravanStock(Item.Log));
        Assert.True(road.Distance > Expedition.Crossing);
        Wait(Expedition.Length - road.Distance);
        Assert.True(road.Arrived);
        Assert.True(road.Elapsed > arrivedAtBridge + Expedition.Length - Expedition.Crossing);
        Assert.Null(yard.Road);
        Assert.Contains("ROAD CLEAR", yard.Incident);
    }
}
