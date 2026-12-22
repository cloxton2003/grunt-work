using System.Numerics;

namespace GruntWork.Core;

public enum Keep { Mudwall, Frostfang, Bogkeep }

public sealed partial class Siege
{
    public Keep Map { get; }
    public Vector2 TerrainCenter => Map == Keep.Frostfang ? new(430, 472) : new(704, 486);
    public const int TerrainWidth = 150, TerrainHeight = 63;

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

    private Vector2 TerrainMotion(Worker w, Vector2 move)
    {
        if (Map == Keep.Mudwall) return move;
        var offset = (w.Position - TerrainCenter) / new Vector2(TerrainWidth, TerrainHeight);
        if (offset.LengthSquared() > 1) return move;
        if (Map == Keep.Bogkeep) return move * .62f;
        return Vector2.Lerp(w.Motion, move, .16f);
    }
}
