using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void ThreatIcon(Foe type, int x, int y)
    {
        switch (type)
        {
            case Foe.Giant:
            case Foe.Ogre:
                d.Sprite(outfits, Costumes.Head(type == Foe.Giant ? 4 : 3), x, y, 36, 33);
                if (type == Foe.Giant) d.Sprite(tools, Mace, x + 10, y + 5, 25, 26);
                break;
            case Foe.Engineer: d.Sprite(workshop, Hammer, x, y, 33, 35); break;
            case Foe.Sapper: d.Sprite(tools, Pick, x, y, 33, 35); break;
            case Foe.FireArcher: Flame(x, y, 16); break;
            case Foe.Drummer: WarDrum(x, y); break;
            default:
                var unit = type == Foe.Hound ? Wolf : type is Foe.Shield or Foe.Infantry ? Guard : Knight;
                d.Sprite(workshop, unit, x, y, 34, 34);
                if (type == Foe.Infantry) ArmorPips(x, y + 14, 5);
                break;
        }
    }

    private void Boss(Enemy e, int x, int y, bool approaching)
    {
        Shadow(x, y, 86, 15);
        bool special = e.SpecialTicks > 0;
        float progress = special ? 1 - e.SpecialTicks / (float)Enemy.SpecialWindup : e.Attack / (float)e.Windup;
        int pull = (int)(progress * 32);
        Banner(x - 56, y - 13, 82);
        if (e.Type == Foe.Ram)
        {
            d.Sprite(workshop, Ram, x, y - 57 - pull * .45f, 144, 110, angle: -.003f * pull);
        }
        else
        {
            bool troll = e.Type == Foe.Troll;
            Orc(troll ? new(3, 0, 5, 3) : new(2, e.Type == Foe.King ? 7 : 5, 0, 1), x, y, 14, Wave(2, 7), pull);
            d.Sprite(tools, troll ? Mace : BattleAxe, x + 57, y - 46 - pull, 77, 82);
        }
        if (approaching) return;
        if (progress > 0) Meter(x, y + 15, 138, progress, special ? Red : Gold, 7);
        d.YardAnchor(1242, 99);
        d.Panel(1002, 99, 240, 95, special ? Red : Brass);
        string name = e.Type == Foe.Ram ? "IRON RAM" : e.Type.ToString().ToUpperInvariant();
        d.Text($"{name}  /  P{e.Phase + 1}", 1122, 111, 3, Gold, max: 211);
        Meter(1122, 140, 202, e.Life / e.Max, Red, 10);
        if (special)
        {
            int seconds = (e.SpecialTicks + Siege.TickRate - 1) / Siege.TickRate;
            d.Text($"{e.Intent} {seconds}S / ORE STUNS", 1122, 161, 2, Cream, max: 210);
        }
        else if (e.Plates > 0) ArmorPips(1122, 168, e.Plates);
        else d.Text("EXPOSED / ARROWS", 1122, 161, 2, Teal);
    }
}
