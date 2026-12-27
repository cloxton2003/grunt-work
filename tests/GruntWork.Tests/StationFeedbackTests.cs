using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class StationFeedbackTests
{
    private static Siege Yard(Mode mode = Mode.Practice)
    {
        var party = new Party();
        party.Join("A");
        return new(party, mode, false, 19);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StationUnloadsOncePerStackAtTheReceivingBin(bool thrown)
    {
        var yard = Yard();
        var worker = yard.Crew.Single();
        var bin = yard.Pads.Single(p => p.Job == Job.Input && p.Item == Item.Ore);
        worker.Position = bin.At + new System.Numerics.Vector2(thrown ? 120 : 0, 0);
        worker.Cargo = Item.Ore;
        worker.Count = 2;
        yard.Tick(_ => new Command(default, 0, 0, thrown, false, false));
        Assert.Equal(2, worker.Delivered);
        Assert.Equal(bin.At, Assert.Single(yard.Events, e => e.Sound == Sound.Unload).Position);
        yard.Tick(_ => default);
        Assert.DoesNotContain(yard.Events, e => e.Sound == Sound.Unload);
    }

    [Theory]
    [InlineData(Item.Log, Sound.Chop)]
    [InlineData(Item.Ore, Sound.Mine)]
    [InlineData(Item.Tar, Sound.Scoop)]
    public void HarvestHitsOnceAndStillTakes38Ticks(Item item, Sound sound)
    {
        var yard = Yard();
        var worker = yard.Crew.Single();
        worker.Position = yard.Pads.Single(p => p.Job == Job.Gather && p.Item == item).At;
        int strikes = 0;
        for (int tick = 1; tick <= 38; tick++)
        {
            yard.Tick(_ => default);
            Assert.Equal(tick == 38 ? 1 : 0, worker.Count);
            foreach (var strike in yard.Events.Where(e => e.OperatorSeat == worker.Seat.Number))
            {
                Assert.Equal(sound, strike.Sound);
                Assert.InRange(worker.Stroke, Worker.Contact, Worker.Contact + 1f / 38);
                strikes++;
            }
        }
        Assert.Equal(1, strikes);
        Assert.Equal(0, worker.Stroke);
    }

    [Fact]
    public void ReturnedWoodNeedsNoAxe()
    {
        var yard = Yard();
        var worker = yard.Crew.Single();
        worker.Position = yard.Pads.Single(p => p.Job == Job.Gather && p.Item == Item.Log).At;
        yard.Reserve[(int)Item.Log] = 1;
        for (int i = 0; i < 13; i++)
        {
            yard.Tick(_ => default);
            Assert.Equal(0, worker.Stroke);
        }
        Assert.Contains(yard.Events, e => e.Sound == Sound.Pickup);
    }

    [Theory]
    [InlineData(Item.Iron, Sound.Forge)]
    [InlineData(Item.Arrows, Sound.Bind)]
    [InlineData(Item.Kit, Sound.Hammer)]
    [InlineData(Item.Oil, Sound.Stir)]
    public void AutomaticBatchSoundsAtCompletionWithoutWorkerStrike(Item product, Sound sound)
    {
        var yard = Yard();
        var worker = yard.Crew.Single();
        var machine = yard.Machines.Single(m => m.Recipe.Product == product);
        worker.Position = machine.Building.Position + new System.Numerics.Vector2(0, 60);
        Array.Clear(machine.Stock);
        yard.Tick(_ => default);
        Assert.Equal(0, worker.Stroke);
        machine.Stock[(int)machine.Recipe.First] = 1;
        if (machine.Recipe.Second != Item.None) machine.Stock[(int)machine.Recipe.Second] = 1;
        machine.Progress = .999f;
        yard.Tick(_ => default);
        Assert.Contains(yard.Events, e => e.Sound == sound && e.OperatorSeat == null);
        Assert.Equal(machine.Recipe.Yield, machine.Stock[(int)product]);
        yard.Tick(_ => default);
        Assert.Equal(0, worker.Stroke);
    }

    [Fact]
    public void OneWarningPerWaveEvenWithMoreSpawnsAndRepeatedPractice()
    {
        var yard = Yard();
        for (int drill = 0; drill < 2; drill++)
        {
            int groups = 0;
            int ticks = Siege.Duration - yard.Clock;
            for (int tick = 0; tick < ticks; tick++)
            {
                yard.Enemies.Clear();
                yard.Tick(_ => default);
                if (yard.Enemies.Count > 0) groups++;
                Assert.Equal(yard.Clock == 0 ? 1 : 0, yard.Events.Count(e => e.Sound == Sound.WaveStart));
            }
            Assert.True(groups > 1);
        }
    }

    [Fact]
    public void CallsRespectPrepCooldownAndLockedRecipes()
    {
        var yard = Yard(Mode.Endless);
        var calls = new SupplyCalls();
        foreach (var machine in yard.Machines) Array.Clear(machine.Stock);
        List<(int Clock, Item Item)> heard = [];
        while (!yard.Cleared)
        {
            if (calls.Step(yard) is SupplyCall call) heard.Add((yard.Clock, call.Item));
            yard.Enemies.Clear();
            yard.Tick(_ => default);
        }
        Assert.Equal([(12 * Siege.TickRate, Item.Arrows), (32 * Siege.TickRate, Item.Ore)], heard);
        Assert.Null(calls.Step(Yard()));
    }
}
