using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void RoadOrders(Siege world, Expedition road)
    {
        d.Panel(22, 15, 211, 67);
        d.Text("CARAVAN", 96, 26, 3, max: 113);
        d.Text(road.Integrity.ToString(), 190, 26, 3, road.Integrity < 40 ? Red : Gold, max: 53);
        Meter(127, 58, 171, road.Integrity / 100f, Red);

        d.Panel(442, 13, 396, 72);
        d.Text("THE CANYON PASS", 640, 22, 3, Cream);
        const int start = 474, width = 332;
        int cart = start + (int)(road.Progress * width);
        d.Rod(start, 62, start + width, 62, 3, Muted);
        d.Line(start, 62, cart, 62, 4, Gold);
        ReadOnlySpan<int> markers = [Expedition.FirstStop, Expedition.Ambush, Expedition.Crossing, Expedition.Length];
        foreach (int distance in road.SecondLeg ? markers[1..] : markers)
        {
            int x = start + width * distance / Expedition.Length;
            d.Oval(x, 62, 10, 10, Black);
            d.Oval(x, 62, 7, 7, road.Distance > distance ? Teal : Cream);
            if (road.Distance < distance) d.Oval(x, 62, 4, 4, Slate);
        }
        d.Sprite(caravan, Wagon, cart, 60, 32, 33);

        d.Panel(1006, 15, 252, 65);
        int slot = 1036;
        foreach (var item in Siege.CaravanGoods)
        {
            int count = world.CaravanStock(item);
            Goods(item, slot, 48, 17);
            d.Text(count.ToString(), slot + 35, 36, 3, count == 0 ? Red : Cream);
            slot += 81;
        }

        var (title, first, second) = Orders(world, road);
        d.Panel(20, 588, 240, 112, Gold);
        d.Text(title, 140, 603, 3, Gold, max: 211);
        d.Box(39, 632, 202, 1, Brass);
        d.Text(first, 140, 643, 2, max: 210);
        d.Text(second, 140, 667, 2, max: 210);
        if (world.Crew.Any(w => w.Count > 0 && road.AtWagon(w.Position)))
            ConfirmPrompt("STOW", 1110, 649);
    }

    private static (string Title, string First, string Second) Orders(Siege world, Expedition road)
    {
        switch (road.Stop)
        {
            case RoadStop.Tree:
                return ("FALLEN TREE", "STOP AT THE TRUNK TO CHOP", "TEAM UP TO CUT FASTER");
            case RoadStop.Bridge:
                if (world.NeedsSalvage(road))
                    return ("BROKEN BRIDGE", "CHOP WOOD BY THE BRIDGE", "BRING LOGS TO THE GAP");
                if (world.CaravanStock(Item.Log) == 0)
                    return ("BROKEN BRIDGE", "BRING YOUR LOGS", "TO THE CROSSING");
                return ("BROKEN BRIDGE", "TAKE LOGS FROM THE LEFT RAIL", "TO THE CROSSING");
        }
        if (road.Escorts.Any(e => e.SniperLife > 0))
            return ("CLIFF AMBUSH", "SUPPLY BOTH ARCHERS", "TO SILENCE THE LOOKOUTS");
        if (road.FallingRock != null)
            return ("ROCKSLIDE!", "DODGE THE RED CIRCLE", "USE THE OTHER FLANK");
        if (road.CampInReach)
            return ("ABANDONED CAMP", "STOP BY THE TENT FOR", "EXTRA ARROWS AND A KIT");
        if (road.Integrity < 100 && world.CaravanStock(Item.Kit) > 0)
            return ("WAGON DAMAGED", "TAKE A KIT FROM THE RIGHT", "TO THE CENTER OF THE CART");
        if (road.Escorts.Any(e => e.NeedsRepair))
            return ("SHIELDS DOWN", "BRING LOGS OR KITS TO GUARDS", "KEEP THE ARCHERS SUPPLIED");
        return ($"TO {world.Destination}".ToUpperInvariant(), "STOP AT THE CART FOR ARROWS", "WALK THEM TO THE ARCHERS");
    }
}
