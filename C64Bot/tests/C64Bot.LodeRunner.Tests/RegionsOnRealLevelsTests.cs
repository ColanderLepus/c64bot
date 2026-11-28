using C64Bot.Libretro.Tests;

namespace C64Bot.LodeRunner.Tests;

[Collection(LodeRunnerCollection.Name)]
public class RegionsOnRealLevelsTests(LodeRunnerReadyToStart lodeRunner)
{
    // Level 17 as in lode-runner.md: he starts on a ledge that every way leads off into a well, and the middle of the
    // level is a box.
    [CoreFact]
    public void Regions_Level17_AreTheOnesKnown()
    {
        // Arrange
        lodeRunner.Starter.StartLevel(lodeRunner.Levels[17].WithoutGuards());
        lodeRunner.RunUntilSetUp();
        Assert.True(GameState.TryRead(lodeRunner.Core.SystemRam, out var state));

        // Act
        var regions = new Regions(state);

        // Assert
        Assert.Equal(8, regions.All.Count);
        Assert.Equal(6, regions.Start?.Number);
        Assert.Equal(
            [(1, 8), (2, 1), (4, 8), (6, 1), (6, 8)],
            regions.Falls.Select(fall => (fall.From.Number, fall.To.Number)).Distinct().Order());
        Assert.Equal([3, 5, 7], regions.All.Where(region => region.IsBox).Select(region => region.Number));
        Assert.Equal([8], regions.All.Where(region => region.IsWell).Select(region => region.Number));
        Assert.Same(regions.Of(new TilePosition(1, 2)), regions.Of(new TilePosition(1, 13)));
        Assert.NotSame(regions.Of(new TilePosition(3, 2)), regions.Of(new TilePosition(5, 2)));
    }
}
