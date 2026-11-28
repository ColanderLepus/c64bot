using static C64Bot.LodeRunner.Tests.TestStates;

namespace C64Bot.LodeRunner.Tests;

public class LevelMapTests
{
    [Fact]
    public void GoldIn_GoldInTheAirOnAFallInsideTheRegion_IsTheRegions()
    {
        // Arrange: he walks off the floor at D0 past the gold, and climbs back up the ladder.
        var state = State("""
            @HP @
            @H@$@
            @H  @
            @@@@@
            """);

        // Act
        var map = new LevelMap(state);

        // Assert
        Assert.Contains(new TilePosition(3, 1), map.GoldIn(map.Regions.Of(new TilePosition(2, 0))!));
        Assert.Empty(map.OutOfReach);
    }

    [Fact]
    public void GoldOn_GoldInTheAirOnAFallBetweenRegions_IsOnTheFall()
    {
        // Arrange
        var state = State("""
            @P   @
            @@@$ @
            @    @
            @@@@@@
            """);

        // Act
        var map = new LevelMap(state);

        // Assert
        var fall = Assert.Single(map.Regions.Of(new TilePosition(1, 0))!.FallsOut);
        Assert.Equal([new TilePosition(3, 1)], map.GoldOn(fall));
        Assert.Empty(map.GoldIn(fall.From));
        Assert.Empty(map.GoldIn(fall.To));
    }

    [Fact]
    public void Pits_GoldInTheAirUnderABrick_OnlyAPitTakes()
    {
        // Arrange
        var state = State("""
            @P  @
            @@#@@
            @@$@@
            @@ @@
            @   @
            @@@@@
            """);

        // Act
        var map = new LevelMap(state);

        // Assert
        Assert.Single(map.Pits, pit => pit.Gold.Contains(new TilePosition(2, 2)));
        Assert.All(map.Regions.All, region => Assert.Empty(map.GoldIn(region)));
        Assert.Empty(map.OutOfReach);
    }

    [Fact]
    public void OutOfReach_GoldInARoomOfSolidBlocks_IsOutOfReach()
    {
        // Arrange
        var state = State("""
            @P  @
            @@@@@
            @$@ @
            @@@@@
            """);

        // Act
        var map = new LevelMap(state);

        // Assert
        Assert.Equal([new TilePosition(1, 2)], map.OutOfReach);
    }

    [Fact]
    public void LeadsOut_UpALadderToTheTopRow_ButNotFromAWell()
    {
        // Arrange
        var state = State("""
            @    @
            @HP  @
            @@@@ @
            @    @
            @@@@@@
            """);

        // Act
        var map = new LevelMap(state);

        // Assert
        Assert.True(map.LeadsOut(map.Regions.Of(new TilePosition(2, 1))!));
        Assert.False(map.LeadsOut(map.Regions.Of(new TilePosition(1, 3))!));
    }
}
