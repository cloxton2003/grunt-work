using System.Numerics;

namespace GruntWork.Core;

public enum Keep { Mudwall, Frostfang, Bogkeep }

public sealed partial class Siege
{
    public Keep Map { get; }
    public Vector2 TerrainCenter => Map == Keep.Frostfang ? new(415, 456) : new(682, 478);
    public const int TerrainWidth = 150, TerrainHeight = 63;
    public Vector2 Band => Map switch
    {
        Keep.Frostfang => new(790, 637),
        Keep.Bogkeep => new(445, 631),
        _ => new(490, 627)
    };
    public Vector2 Well => Map switch
    {
        Keep.Frostfang => new(835, 485),
        Keep.Bogkeep => new(399, 490),
        _ => new(445, 485)
    };

    private void ArrangeYard()
    {
        if (Map == Keep.Frostfang)
        {
            for (int i = 0; i < Machines.Length; i++)
            {
                var r = Recipes[i];
                Machines[i] = new(r with { X = 1280 - r.X, Side = -r.Side });
            }
            for (int i = 0; i < Pads.Count; i++)
            {
                var p = Pads[i];
                if (p.Job == Job.Gather)
                    Pads[i] = p with { At = new(1280 - p.At.X, p.At.Y) };
            }
        }
        if (Map == Keep.Bogkeep)
        {
            Machines[1] = new(Recipes[1] with { X = Recipes[2].X, Side = -1 });
            Machines[2] = new(Recipes[2] with { X = Recipes[1].X, Side = 1 });
        }
    }

    public bool OnHazard(Vector2 position)
    {
        if (Map == Keep.Mudwall || Road != null) return false;
        var offset = (position - TerrainCenter) / new Vector2(TerrainWidth, TerrainHeight);
        return offset.LengthSquared() <= 1;
    }

    private Vector2 TerrainMotion(Worker w, Vector2 move)
    {
        if (!OnHazard(w.Position)) return move;
        if (Map == Keep.Bogkeep) return move * .62f;
        return Vector2.Lerp(w.Motion, move, .16f);
    }
}
