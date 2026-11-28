using C64Bot.Libretro;
using static C64Bot.LodeRunner.Tests.TestStates;

namespace C64Bot.LodeRunner.Tests;

public class LevelGraphTests
{
    // Places and runs

    [Fact]
    public void Places_AreWhereSomethingHoldsHim()
    {
        // Arrange
        var state = State("""
            P -- @
            H    @
            H@@  @
            @@@@@@
            """);

        // Act
        var places = new LevelGraph(state).Places;

        // Assert
        TilePosition[] held = [new(0, 0), new(0, 1), new(0, 2), new(1, 1), new(2, 1), new(2, 0), new(3, 0), new(3, 2)];
        TilePosition[] inTheAir = [new(1, 0), new(4, 0), new(3, 1), new(4, 1)];
        Assert.All(held, place => Assert.Contains(place, places));
        Assert.All(inTheAir, tile => Assert.DoesNotContain(tile, places));
    }

    [Fact]
    public void RunsFrom_AlongAFloor_GoesToTheWall()
    {
        // Arrange
        var graph = new LevelGraph(State("""
            @P    @
            @@@@@@@
            """));

        // Act
        var runs = graph.RunsFrom(new TilePosition(1, 0));

        // Assert
        var run = Assert.Single(runs);
        Assert.Equal(MoveKind.Right, run.Way);
        Assert.Equal(new TilePosition(5, 0), run.To);
        Assert.Equal(4, run.Moves.Count);
        Assert.Equal(Enumerable.Repeat(Joystick.Right, 20), run.Passes);
    }

    [Fact]
    public void RunsFrom_AlongABrickFloor_GoesPastWhereHeCouldDig()
    {
        // Arrange
        var graph = new LevelGraph(State("""
            @P    @
            @######
            @@@@@@@
            """));

        // Act
        var run = Assert.Single(graph.RunsFrom(new TilePosition(1, 0)));

        // Assert
        Assert.Equal(new TilePosition(5, 0), run.To);
    }

    [Fact]
    public void RunsFrom_TowardsALadderDown_StopsAboveIt()
    {
        // Arrange
        var graph = new LevelGraph(State("""
            @P    @
            @@@H@@@
            @  H  @
            @@@@@@@
            """));

        // Act
        var run = Assert.Single(graph.RunsFrom(new TilePosition(1, 0)));

        // Assert
        Assert.Equal(new TilePosition(3, 0), run.To);
        Assert.Equal(2, run.Moves.Count);
    }

    [Fact]
    public void RunsFrom_OffAnEdge_EndsWhereHeLands()
    {
        // Arrange
        var graph = new LevelGraph(State("""
            @P
            @@
            @
            @@@@
            """));

        // Act
        var run = Assert.Single(graph.RunsFrom(new TilePosition(1, 0)));

        // Assert
        Assert.Equal(new TilePosition(2, 2), run.To);
        Assert.Single(run.Moves);
        Assert.Equal(13, run.Passes.Count);
    }

    [Fact]
    public void RunsFrom_TowardsGold_StopsAtIt()
    {
        // Arrange
        var graph = new LevelGraph(State("""
            @P $  @
            @@@@@@@
            """));

        // Act
        var run = Assert.Single(graph.RunsFrom(new TilePosition(1, 0)));

        // Assert
        Assert.Equal(new TilePosition(3, 0), run.To);
    }

    [Fact]
    public void RunsFrom_AlongARope_StopsAtEachTileWhereHeCanLetGo()
    {
        // Arrange
        var graph = new LevelGraph(State("""
            @P---@
            @    @
            @@@@@@
            """, on: Tile.Rope));

        // Act
        var runs = graph.RunsFrom(new TilePosition(1, 0));

        // Assert
        Assert.Equal([MoveKind.Right, MoveKind.Down], runs.Select(run => run.Way).Order());
        Assert.Equal(new TilePosition(2, 0), runs.Single(run => run.Way == MoveKind.Right).To);
    }

    [Fact]
    public void RunsFrom_NotAPlace_GivesNone()
    {
        // Arrange
        var graph = new LevelGraph(State("""
            P
            @
            """));

        // Act
        var runs = graph.RunsFrom(new TilePosition(1, 0));

        // Assert
        Assert.Empty(runs);
    }
}
