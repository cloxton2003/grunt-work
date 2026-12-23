using GruntWork.Core;
using GruntWork.Game;

namespace GruntWork.Tests;

public class RecruitArtTests
{
    [Fact]
    public void EachRecruitAndStartingGruntHasItsOwnAtlasCell()
    {
        var cells = new HashSet<int>();
        foreach (var recruit in Roster.All)
        {
            for (int seat = 0; seat < 6; seat++)
            {
                var art = RecruitArt.For(recruit.Talent, seat);
                Assert.InRange(art.Cell, 0, 35);
                if (seat == 0 || recruit.Talent == Talent.Steady)
                    Assert.True(cells.Add(art.Cell), $"Duplicate portrait for {recruit.Name}, seat {seat}");
                else
                    Assert.Equal(RecruitArt.For(recruit.Talent), art);
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReducedMotionStopsEveryGaitAndIdle(bool walking)
    {
        foreach (var recruit in Roster.All)
        {
            var art = RecruitArt.For(recruit.Talent);
            var frames = Enumerable.Range(0, 60);
            Assert.All(frames, frame => Assert.Equal(default, art.Animate(frame, walking, true)));
            Assert.True(frames.Select(frame => art.Animate(frame, walking, false)).Distinct().Count() > 1);
        }
    }
}
