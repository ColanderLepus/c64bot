using static C64Bot.LodeRunner.Tests.TestStates;

namespace C64Bot.LodeRunner.Tests;

public class RegionsTests
{
    [Fact]
    public void Of_FloorsJoinedByALadder_AreOneRegion()
    {
        // Arrange
        var state = State("""
            @P    @
            @@@H@@@
            @  H  @
            @@@@@@@
            """);

        // Act
        var regions = new Regions(state);

        // Assert
        Assert.Same(regions.Of(new TilePosition(1, 0)), regions.Of(new TilePosition(5, 2)));
        Assert.Empty(regions.Of(new TilePosition(1, 0))!.FallsOut);
    }

    [Fact]
    public void Of_ATileWhereNothingHoldsHim_IsNoRegion()
    {
        // Arrange
        var state = State("""
            @P   @
            @@@  @
            @    @
            @@@@@@
            """);

        // Act
        var regions = new Regions(state);

        // Assert
        Assert.Null(regions.Of(new TilePosition(3, 0)));
    }

    [Fact]
    public void Falls_OffALedge_LeadIntoAWellBelow()
    {
        // Arrange
        var state = State("""
            @P   @
            @@@  @
            @    @
            @@@@@@
            """);

        // Act
        var regions = new Regions(state);

        // Assert
        var (ledge, below) = (regions.Of(new TilePosition(1, 0))!, regions.Of(new TilePosition(1, 2))!);
        Assert.NotSame(ledge, below);
        var fall = Assert.Single(ledge.FallsOut);
        Assert.Same(below, fall.To);
        Assert.Equal((new TilePosition(2, 0), new TilePosition(3, 2)), (fall.Start, fall.End));
        Assert.Equal([new TilePosition(3, 0), new TilePosition(3, 1)], fall.Through.OrderBy(tile => tile.Row));
        Assert.True(below.IsWell);
        Assert.False(ledge.IsWell);
    }

    [Fact]
    public void Falls_ThroughATrapBrick_GoThroughIt()
    {
        // Arrange
        var state = State("""
            @P   @
            @@T@@@
            @    @
            @@@@@@
            """);

        // Act
        var regions = new Regions(state);

        // Assert
        var fall = Assert.Single(regions.Of(new TilePosition(1, 0))!.FallsOut);
        Assert.Same(regions.Of(new TilePosition(2, 2)), fall.To);
        Assert.Contains(new TilePosition(2, 1), fall.Through);
    }

    [Fact]
    public void Falls_LettingGoOfARopeAboveAFloor_DropStraightOntoIt()
    {
        // Arrange
        var state = State("""
            @P--@
            @@  @
            @@@@@
            """);

        // Act
        var regions = new Regions(state);

        // Assert
        var rope = regions.Of(new TilePosition(1, 0))!;
        Assert.Same(rope, regions.Of(new TilePosition(2, 0)));
        var fall = Assert.Single(rope.FallsOut, fall => fall.Start == new TilePosition(2, 0));
        Assert.Equal(new TilePosition(2, 1), fall.End);
        Assert.Empty(fall.Through);
    }

    [Fact]
    public void IsBox_ASealedRoomHeDoesntStartIn_IsABox()
    {
        // Arrange
        var state = State("""
            @P @@@
            @@@@ @
            @@@@@@
            """);

        // Act
        var regions = new Regions(state);

        // Assert
        Assert.True(regions.Of(new TilePosition(4, 1))!.IsBox);
        Assert.False(regions.Of(new TilePosition(1, 0))!.IsBox);
    }

    [Fact]
    public void Start_InTheAir_IsWhereHeLands()
    {
        // Arrange
        var state = State("""
            @ P  @
            @@  @@
            @    @
            @@@@@@
            """, falling: true);

        // Act
        var regions = new Regions(state);

        // Assert
        Assert.NotNull(regions.Start);
        Assert.Same(regions.Of(new TilePosition(2, 2)), regions.Start);
    }

    [Fact]
    public void All_AreNumberedFromTheTopLeft()
    {
        // Arrange
        var state = State("""
            @P   @
            @@@  @
            @    @
            @@@@@@
            """);

        // Act
        var regions = new Regions(state);

        // Assert
        Assert.Equal(1, regions.Of(new TilePosition(1, 0))!.Number);
        Assert.Equal(2, regions.Of(new TilePosition(1, 2))!.Number);
        Assert.Equal(Enumerable.Range(1, regions.All.Count), regions.All.Select(region => region.Number));
    }
}
