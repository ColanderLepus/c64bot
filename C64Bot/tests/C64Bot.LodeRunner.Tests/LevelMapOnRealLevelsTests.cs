using C64Bot.Libretro.Tests;

namespace C64Bot.LodeRunner.Tests;

// Level 17's map, as written up in lode-runner.md.
[Collection(LodeRunnerCollection.Name)]
public class LevelMapOnRealLevelsTests(LodeRunnerReadyToStart lodeRunner)
{
    [CoreFact]
    public void LevelMap_Level17_HasItsGoldWhereItsKnownToBe()
    {
        // Arrange
        lodeRunner.Starter.StartLevel(lodeRunner.Levels[17].WithoutGuards());
        lodeRunner.RunUntilSetUp();
        Assert.True(GameState.TryRead(lodeRunner.Core.SystemRam, out var state));

        // Act
        var map = new LevelMap(state);

        // Assert: F4 he takes falling through the trap brick inside region 1, I4 only through H4, dug from G3.
        var gold = map.Regions.All.ToDictionary(region => region.Number, region => map.GoldIn(region).Select(Name).ToArray());
        Assert.Equal(["F4"], gold[1]);
        Assert.Equal(["N24", "P18"], gold[2]);
        Assert.Equal(["G17", "N15", "P9"], gold[3]);
        Assert.Equal(["G8"], gold[4]);
        Assert.Equal(["I24"], gold[5]);
        Assert.Equal(["K24"], gold[7]);
        Assert.Contains(map.Pits, pit => pit.From.Number == 1 && pit.To.Number == 6 && pit.Gold.Select(Name).Contains("I4"));
        Assert.Empty(map.OutOfReach);
        Assert.Equal([1, 2, 6], map.Regions.All.Where(map.LeadsOut).Select(region => region.Number));
    }

    private static string Name(TilePosition tile) => $"{(char)('A' + tile.Row)}{tile.Column}";
}
