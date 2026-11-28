using C64Bot.Libretro.Tests;

namespace C64Bot.LodeRunner.Tests;

// The pits found on levels 9, 17 and 56, as written up in lode-runner.md.
[Collection(LodeRunnerCollection.Name)]
public class PitsOnRealLevelsTests(LodeRunnerReadyToStart lodeRunner)
{
    [CoreFact]
    public void AllIn_Level9_GoesThroughEachSmallRoomAndOutOfTheChamber()
    {
        // Arrange
        var (state, regions) = Level(9);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert: each room through one of its walls from the roof, in 6 holes, down into the chamber; and out of the
        // chamber through N12, dug from M13, to N11.
        Assert.Contains(pits, pit => Way(pit) == "1 > 8 > 7" && pit.Digs.Count == 6 && pit.Gold.Contains(Tile("H12")));
        Assert.Contains(pits, pit => Way(pit) == "1 > 9 > 7" && pit.Digs.Count == 6 && pit.Gold.Contains(Tile("H16")));
        var chamber = Assert.Single(pits, pit => Way(pit) == "7 > 10");
        Assert.Equal([new PitDig(Tile("N12"), Tile("M13"))], chamber.Digs);
        Assert.Equal(Tile("N11"), chamber.Landing);
        Assert.Contains(pits, pit => Way(pit) == "3 > 5 > 7" && pit.Gold.Contains(Tile("E23")));
    }

    [CoreFact]
    public void AllIn_Level17_LeadsOutOfTheDeadEndAndIntoTheBoxes()
    {
        // Arrange
        var (state, regions) = Level(17);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        Assert.Equal([Tile("O7")], Single(pits, "8 > 3").Digs.Select(dig => dig.Hole));
        Assert.Equal([Tile("O17")], Single(pits, "3 > 2").Digs.Select(dig => dig.Hole));
        Assert.Equal(6, Single(pits, "2 > 4").Digs.Count);
        Assert.Equal(8, Single(pits, "2 > 5 > 7 > 2").Digs.Count);
    }

    [CoreFact]
    public void AllIn_Level56_DigsOutOfEachWellFromItsRope()
    {
        // Arrange
        var (state, regions) = Level(56);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert: the ledge gold first, the bricks beside the bowl's floor from the rope, then 3, 2 and 1 holes down.
        foreach (var way in (string[])["3 > 6 > 1", "4 > 7 > 1", "5 > 8 > 1"])
        {
            var pit = Single(pits, way);
            Assert.Equal(8, pit.Digs.Count);
            Assert.Equal([2, 3, 2, 1], pit.Digs.GroupBy(dig => dig.Hole.Row).Select(layer => layer.Count()));
        }
    }

    private (GameState State, Regions Regions) Level(int number)
    {
        lodeRunner.Starter.StartLevel(lodeRunner.Levels[number].WithoutGuards());
        lodeRunner.RunUntilSetUp();
        Assert.True(GameState.TryRead(lodeRunner.Core.SystemRam, out var state));
        return (state, new Regions(state));
    }

    private static Pit Single(IReadOnlyList<Pit> pits, string way) => Assert.Single(pits, pit => Way(pit) == way);

    private static string Way(Pit pit) =>
        string.Join(" > ", new[] { pit.From }.Concat(pit.Through).Append(pit.To).Select(region => region.Number));

    // A tile named as in the pictures: its row's letter, then its column.
    private static TilePosition Tile(string name) => new(int.Parse(name[1..]), name[0] - 'A');
}
