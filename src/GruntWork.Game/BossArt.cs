using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void ThreatIcon(Foe type, int x, int y)
    {
        if (type == Foe.Ogre)
            d.Sprite(outfits, Costumes.Head(3), x, y, 36, 33);
        else
            d.Sprite(workshop, type == Foe.Hound ? Wolf : type == Foe.Shield ? Guard : Knight, x, y, 34, 34);
    }

    private void Boss(Enemy e, int x, int y, bool approaching)
    {
        Shadow(x, y, 86, 15);
        int pull = e.Attack * 32 / e.Windup;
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
        if (pull > 0) Meter(x, y + 18, 158, e.Attack / (float)e.Windup, Gold);
        d.YardAnchor(1242, 104);
        d.Panel(1002, 104, 240, 86);
        d.Text(e.Type == Foe.Ram ? "IRON RAM" : e.Type.ToString(), 1122, 119, 3, Gold);
        Meter(1122, 154, 210, e.Life / e.Max, Red, 14);
    }
}
