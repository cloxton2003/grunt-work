using GruntWork.Core;
using static GruntWork.Game.Ink;

namespace GruntWork.Game;

internal sealed partial class Picture
{
    private void Celebrate(Siege result)
    {
        bool win = result.Health > 0;
        if (win)
            for (int i = 0; i < 92; i++) d.Box(45 + i * 181 % 1190, game.Settings.ReducedMotion ? i * 79 % 640 : (time * 2 + i * 79) % 660, 7, 12, Seats[i % 6]);
        d.Label(win ? "WALL HELD!" : "DOOR FOR SALE", 640, 42, 7, Gold);
        string verdict = win ? "THE ARCHERS TAKE ALL THE CREDIT" : $"WAVE {result.Wave}  /  SLIGHTLY USED. ONE CAREFUL OWNER.";
        if (result.Campaign) verdict = win ? "THE KING HAS FALLEN! THE NORTH IS OURS" : "THE STARTING FORTRESS HAS FALLEN";
        if (result.Endless) verdict = $"WAVE {result.Wave}   /   SCORE {result.Score}   /   " +
            (game.Ranked ? $"{(game.NewRecord ? "NEW BEST" : "BEST")} {game.Settings.Record(result.Relaxed)}" : "UNRANKED");
        d.Label(verdict, 640, 115, 3);
        int spacing = 1170 / result.Crew.Count;
        for (int i = 0; i < result.Crew.Count; i++)
        {
            var w = result.Crew[i];
            int x = 55 + spacing * i + spacing / 2;
            d.Panel(x - 92, 160, 184, 226, Seats[w.Seat.Number]);
            d.Mark(w.Seat.Number, x, 186);
            DrawRecruit(w.Seat, x, 298 + (win ? Wave(7, 6 + i) : 0), 10, arm: win ? 26 : 0);
            var award = CrewAward.For(w);
            d.Label(award.Title, x, 207, 2, Gold, 164);
            d.Text(award.Stat, x, 317, 3, Cream, true, 164);
            d.Text(award.Amount.ToString(), x, 349, 3, Gold);
        }
        Menu(Session.Results, 410);
        if (win) Payday(636, 60);
        else Footer($"CREW  {Roster.All.Count(r => r.IsUnlocked(game.Settings.Best))}/{Roster.All.Length}    /    BEST WAVE  {game.Settings.Best}");
    }
}
