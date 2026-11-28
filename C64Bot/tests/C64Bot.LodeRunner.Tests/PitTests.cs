using static C64Bot.LodeRunner.Tests.TestStates;

namespace C64Bot.LodeRunner.Tests;

public class PitTests
{
    [Fact]
    public void AllIn_BrickBesideHimWithARoomBelow_IsOneHole()
    {
        // Arrange
        var state = State("""
            @P  @
            @@#@@
            @   @
            @@@@@
            """);
        var regions = new Regions(state);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        var pit = Assert.Single(pits);
        Assert.Same(regions.Of(new TilePosition(1, 0)), pit.From);
        Assert.Same(regions.Of(new TilePosition(2, 2)), pit.To);
        Assert.Equal([new TilePosition(2, 1)], pit.Digs.Select(dig => dig.Hole));
        Assert.Equal(new TilePosition(2, 2), pit.Landing);
    }

    [Fact]
    public void AllIn_BesideALadder_IsTheColumnAlone()
    {
        // Arrange
        var state = State("""
             P
            @H#@
            @H#@
            @H#@
            @@ @
            @@@@
            """);
        var regions = new Regions(state);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert: from the top down, the lower two from the ladder.
        var pit = Assert.Single(pits, pit => pit.To == regions.Of(new TilePosition(2, 4)));
        Assert.Equal([new TilePosition(2, 1), new TilePosition(2, 2), new TilePosition(2, 3)], pit.Digs.Select(dig => dig.Hole));
        Assert.Equal([new TilePosition(1, 1), new TilePosition(1, 2)], pit.Digs.Skip(1).Select(dig => dig.From));
    }

    [Fact]
    public void AllIn_NothingToStandOnBeside_IsATriangle()
    {
        // Arrange
        var state = State("""
            @P     @
            @######@
            @######@
            @######@
            @      @
            @@@@@@@@
            """);
        var regions = new Regions(state);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        var pit = Assert.Single(pits, pit => pit.To == regions.Of(new TilePosition(1, 4)));
        Assert.Equal([3, 2, 1], pit.Digs.GroupBy(dig => dig.Hole.Row).Select(layer => layer.Count()));
    }

    // Like the small rooms of level 9: once in the room, he can dig only one of the two bricks below him, since that
    // takes away the floor he'd stand on for the other. So the pit out goes through a wall, dug from the roof.
    [Fact]
    public void AllIn_ARoomTooNarrowToDigOutOf_IsWidenedFromOutside()
    {
        // Arrange
        var state = State("""
            @P       @
            @########@
            @##$ ####@
            @########@
            @########@
            @        @
            @@@@@@@@@@
            """);
        var regions = new Regions(state);
        var room = regions.Of(new TilePosition(3, 2))!;

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        var pit = Assert.Single(pits, pit => pit.Through.Contains(room) && pit.Gold.Contains(new TilePosition(3, 2)));
        Assert.Same(regions.Of(new TilePosition(1, 0)), pit.From);
        Assert.Same(regions.Of(new TilePosition(1, 5)), pit.To);
        Assert.Contains(pit.Digs, dig => dig.Hole == new TilePosition(2, 2) || dig.Hole == new TilePosition(5, 2));
        Assert.Equal(6, pit.Digs.Count);
    }

    [Fact]
    public void AllIn_SomethingUnderTheBottomHole_StepsOutOfItToTheSide()
    {
        // Arrange
        var state = State("""
            @P @@@
            @@#  @
            @@@@@@
            """);
        var regions = new Regions(state);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        var pit = Assert.Single(pits);
        Assert.Same(regions.Of(new TilePosition(3, 1)), pit.To);
        Assert.Equal([new TilePosition(2, 1)], pit.Digs.Select(dig => dig.Hole));
        Assert.Equal(new TilePosition(3, 1), pit.Landing);
    }

    [Fact]
    public void AllIn_GoldUnderABrickAboveHisOwnRegion_IsAPitBackIntoIt()
    {
        // Arrange: the floors above and below are one region by the ladder, and only a hole at D1 gets him past D2.
        var state = State("""
            @H P @
            @H@#@@
            @H $ @
            @H   @
            @@@@@@
            """);
        var regions = new Regions(state);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        var pit = Assert.Single(pits);
        Assert.Same(pit.From, pit.To);
        Assert.Equal([new TilePosition(3, 2)], pit.Gold);
    }

    [Fact]
    public void AllIn_ALadderUnderTheBottomHole_ClimbsDownOntoIt()
    {
        // Arrange
        var state = State("""
            @P  @
            @@#@@
            @@H@@
            @@@@@
            """);
        var regions = new Regions(state);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        var pit = Assert.Single(pits);
        Assert.Equal(new TilePosition(2, 2), pit.Landing);
        Assert.Equal(MoveKind.Down, pit.Moves[^1].Kind);
    }

    [Fact]
    public void AllIn_EachPit_PlaysToWhereItLands()
    {
        // Arrange
        var state = State("""
            @P       @
            @########@
            @##$ ####@
            @########@
            @########@
            @        @
            @@@@@@@@@@
            """);
        var regions = new Regions(state);

        // Act
        var pits = Pit.AllIn(state, regions);

        // Assert
        Assert.NotEmpty(pits);
        Assert.All(pits, pit => Assert.Equal(pit.Landing, pit.Moves[^1].End.Player.Position));
        Assert.All(pits, pit => Assert.Equal(
            pit.Digs.Count,
            pit.Moves.Count(move => move.Kind is MoveKind.DigLeft or MoveKind.DigRight)));
    }
}
