using GruntWork.Core;
using Microsoft.Xna.Framework;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private static readonly Rectangle VictoryRibbon = new(0, 1, 1024, 232);
    private static readonly Rectangle NameScroll = new(0, 238, 1024, 227);

    private void Choices(Siege world)
    {
        bool solo = world.Crew.Count == 1;
        ChoiceHeading(world, solo);
        if (solo && game.Hands.TryGetValue(world.Crew[0].Seat.Number, out var hand))
            SoloChoices(world, world.Crew[0], hand);
        else
            CrewChoices(world);
        WavePreview(world);

        var device = game.Team.Captain?.Device;
        bool inspecting = game.Team.Captain is Seat captain &&
            game.Hands.TryGetValue(captain.Number, out var captainHand) && captainHand.Inspecting && !captainHand.Locked;
        Prompt(solo ? Glyph.Horizontal : Glyph.Vertical, "BROWSE", 100, 688);
        Prompt(KeysFor(device).Confirm, game.Voting ? "CAST VOTE" : "SELECT", 325, 688);
        Prompt(InfoKey(device), inspecting ? "CLOSE DETAILS" : "VIEW DETAILS", 548, 688);
        if (inspecting) Prompt(KeysFor(device).Back, "BACK", 901, 688);
        else if (world.Crew.Count < Seats.Length)
        {
            d.Text("NEW PLAYER:", 841, 681, 2, Gold);
            Prompt(Glyph.A, "JOIN", 931, 688);
        }
        Prompt(KeysFor(device).Start, "PAUSE", 1081, 688);
    }

    private void ChoiceHeading(Siege world, bool solo)
    {
        bool overtime = world.Endless && world.Crew.Any(w => w.NextLevel > world.LastWave && game.Hands.ContainsKey(w.Seat.Number));
        bool mastery = game.Hands.Values.Any(h => h.Options.Any(i => Catalog.Perks[i].Tier == Tier.Mastery));
        string title = game.Voting ? "FORTRESS VOTE" : overtime ? "OVERTIME!" : "LEVEL UP!";
        string action = game.Voting ? (solo ? "CHOOSE A FORTRESS UPGRADE" : "MOST VOTES WIN  /  CAPTAIN BREAKS TIES")
            : !solo ? "EACH PLAYER PICKS ONE UPGRADE"
            : mastery ? "CHOOSE A SKILL OR MASTERY" : "CHOOSE ONE UPGRADE";
        d.Sprite(tradeRibbons, VictoryRibbon, 640, 47, 456, 88);
        d.SignText(title, 640, 37, 278, 35, 0xffdf75);
        TradeFrame(392, 84, 496, 40, 0xe3a951, 0x30201d);
        d.Text(action, 640, 93, 3, 0xffda8c, max: 450);

        TradeFrame(1000, 26, 248, 80, 0xd99746, 0x251c1c);
        if (solo && !game.Voting)
        {
            var worker = world.Crew[0];
            int extra = world.PickTarget - worker.Picks - 1;
            d.Label($"LV {worker.NextLevel - 1}", 1074, 39, 4, Cream, 92);
            NextArrow(1138, 54);
            d.Label($"{worker.NextLevel}", 1190, 35, 5, Gold, 62);
            string pending = extra == 0 ? "LAST PICK THIS WAVE" : extra == 1 ? "1 MORE PICK AFTER THIS" : $"{extra} MORE PICKS AFTER THIS";
            d.Text(pending, 1124, 78, 2, Cream, max: 212);
        }
        else if (solo)
        {
            d.Label("CREW BONUS", 1124, 39, 4, Gold, 210);
            d.Text("STARTS NEXT WAVE", 1124, 77, 2);
        }
        else
        {
            int ready = game.Hands.Values.Count(h => h.Locked);
            d.Label($"{ready} / {game.Hands.Count}", 1124, 39, 4, Gold);
            d.Text(game.Voting ? "VOTES LOCKED" : "PICKS LOCKED", 1124, 77, 2);
        }

        string reward = string.Join(" + ", Roster.Unlocks(game.RewardWave).Select(r => r.Name));
        if (reward.Length > 0)
        {
            TradeFrame(978, 106, 292, 33, 0xc49553, 0x30201d);
            d.Text($"UNLOCKED: {reward}", 1124, 115, 2, Gold, max: 268);
        }
    }

    private void NextArrow(int x, int y)
    {
        d.Line(x - 14, y, x + 10, y, 5, Gold);
        d.Line(x + 2, y - 8, x + 12, y + 2, 5, Gold);
        d.Line(x + 2, y + 8, x + 12, y - 2, 5, Gold);
    }

    private void WavePreview(Siege world)
    {
        var next = world.PlanFor(world.Wave + 1);
        TavernPanel(25, 571, 1230, 83);
        d.Text("COMING UP", 124, 590, 2, Gold);
        d.Label($"WAVE {world.Wave + 1}", 124, 611, 4, Cream, 153);
        d.Box(213, 590, 2, 45, 0x916941);
        var enemies = next.Pack.Distinct().ToArray();
        for (int i = 0; i < enemies.Length; i++)
            ThreatIcon(Catalog.Unit(enemies[i]), 354 + (2 * i + 1 - enemies.Length) * 20, 614);
        d.Box(496, 590, 2, 45, 0x916941);
        d.Label(next.Advice, 721, 601, 3, 0xffdfa1, 412);
        d.Box(945, 590, 2, 45, 0x916941);
        int seconds = (game.ChoiceTicks + 59) / 60;
        uint timerInk = seconds <= 5 ? Red : Gold;
        d.Text(game.Voting ? "AUTO-VOTE IN" : "AUTO-PICK IN", 1044, 594, 2, Cream, max: 137);
        d.Label($"{seconds}S", 1176, 586, 4, timerInk, 80);
        Meter(1096, 628, 237, game.ChoiceTicks / (float)Session.ChoiceDuration, timerInk, 9);
    }

    // Chamfered wood, inset metal edge and a dark face. The bright rim also works without motion.
    private void TradeFrame(int x, int y, int width, int height, uint trim, uint face, bool focus = false)
    {
        void Layer(int inset, uint ink)
        {
            int cut = Math.Max(2, Math.Min(10, height / 6) - inset / 2);
            int left = x + inset, top = y + inset, w = width - 2 * inset, h = height - 2 * inset;
            d.Box(left, top + cut, w, h - 2 * cut, ink);
            for (int i = 0; i < cut; i++)
            {
                int edge = cut - i;
                d.Box(left + edge, top + i, w - 2 * edge, 1, ink);
                d.Box(left + edge, top + h - i - 1, w - 2 * edge, 1, ink);
            }
        }

        if (focus)
        {
            for (int size = 9; size >= 3; size -= 2)
            {
                d.Opacity = .11f;
                Layer(-size, 0xff970a);
            }
            d.Opacity = 1;
        }
        Layer(0, focus ? 0xff910eu : 0x140f0eu);
        Layer(2, focus ? 0xffef8b : trim);
        Layer(focus ? 6 : 4, 0x170f0c);
        Layer(focus ? 8 : 6, face);
    }
}
