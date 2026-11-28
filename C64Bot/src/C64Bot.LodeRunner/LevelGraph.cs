using C64Bot.Libretro;

namespace C64Bot.LodeRunner;

/// <summary>
/// A level as a graph: the places where the player can stop, and the runs between them.
/// </summary>
/// <remarks>
/// <para>
/// A place is the middle of a tile where something holds him, so that the joystick decides what he does next: he
/// stands on a floor, is on a ladder, or hangs from a rope. A run goes from a place one way, left, right, up or down,
/// to the next place where he can do more than carry on that way or turn back: where a ladder or a rope starts or
/// ends, where he can climb down or let go, at gold, against a wall, or where a fall lands him. On the way he passes
/// places where all he can do is carry on, turn back, or dig.
/// </para>
/// <para>
/// It's worked out with the game's rules (<see cref="Move"/>, built on <see cref="GameState.Next"/>) on the level as it
/// is in a state, but without its holes and gold. Gold doesn't change how he moves, so the graph holds while he takes
/// it, until the exit ladders appear. Holes and digging aren't in it.
/// </para>
/// </remarks>
public sealed class LevelGraph
{
    private static readonly MoveKind[] Ways = [MoveKind.Left, MoveKind.Right, MoveKind.Up, MoveKind.Down];

    private readonly Dictionary<TilePosition, IReadOnlyList<Run>> _runs = [];

    /// <param name="state">
    /// A state of the level: its tiles, with the exit ladders if they're there. Where the player is, the holes, and
    /// what gold is left don't matter, but for where the gold is, at which runs end.
    /// </param>
    /// <exception cref="NotSupportedException">The level has guards, which the rules don't have yet.</exception>
    public LevelGraph(GameState state)
    {
        // Each place, with its moves on the level without holes and gold.
        var level = state.Level.Replace(Tile.Gold, Tile.Empty);
        var moves = new Dictionary<TilePosition, Dictionary<MoveKind, (Move Move, TilePosition[] Tiles)>>();
        for (var row = 0; row < Level.Height; row++)
        {
            for (var column = 0; column < Level.Width; column++)
            {
                // With no gold left, the top row completes the level, so it's no place to stop.
                var position = new TilePosition(column, row);
                if (level[position] is Tile.Brick or Tile.Solid || (row == 0 && state.GoldLeft == 0))
                    continue;

                var there = StateAt(state, level, position);
                if (there.Next(Joystick.None).Player.Falling)
                    continue;

                moves[position] = Move.AllFrom(there)
                    .Where(move => Ways.Contains(move.Kind))
                    .ToDictionary(move => move.Kind, move => (move, TilesOn(there, move)));
            }
        }

        foreach (var (place, from) in moves)
            _runs[place] = [.. from.Keys.Select(way => Follow(place, way, moves, state.Level))];
    }

    public IReadOnlyCollection<TilePosition> Places => _runs.Keys;

    /// <summary>
    /// Gives the runs from a place, one for each way he can go from there; none if it's not a place.
    /// </summary>
    public IReadOnlyList<Run> RunsFrom(TilePosition place) => _runs.GetValueOrDefault(place, []);

    // Whether it's a place in the graph: the middle of a tile where something holds him.
    internal bool IsPlace(TilePosition tile) => _runs.ContainsKey(tile);

    // He stands, hangs or climbs in the middle of the tile, as when a move ends there, with nothing else changed but the
    // level.
    internal static GameState StateAt(GameState state, Level level, TilePosition position) => new(
        level,
        new Player(position, 0, 0, Pose.Run, Direction.Right, false, null, 0, Direction.Right),
        state.Guards,
        [],
        state.Lives,
        state.Score,
        state.GoldLeft,
        alive: true,
        completed: false);

    // Carries on the same way from the place, past places where he can only carry on or turn back.
    private static Run Follow(
        TilePosition from,
        MoveKind way,
        Dictionary<TilePosition, Dictionary<MoveKind, (Move Move, TilePosition[] Tiles)>> moves,
        Level level)
    {
        var run = new List<(Move Move, TilePosition[] Tiles)> { moves[from][way] };
        var at = from;
        while (run[^1].Move.End is { Completed: false, Player: { OffsetX: 0, OffsetY: 0 } player }
            && player.Position == Next(at, way)
            && moves.TryGetValue(player.Position, out var there)
            && there.ContainsKey(way)
            && there.Keys.All(kind => kind == way || kind == Reverse(way))
            && level[player.Position] != Tile.Gold)
        {
            run.Add(there[way]);
            at = player.Position;
        }

        return new Run(from, way, [.. run.Select(step => step.Move)], [.. run.Select(step => step.Tiles)]);
    }

    // The tiles he's on, pass by pass, in a move from this state.
    private static TilePosition[] TilesOn(GameState start, Move move)
    {
        var tiles = new HashSet<TilePosition> { start.Player.Position };
        var state = start;
        foreach (var joystick in move.Passes)
        {
            state = state.Next(joystick);
            tiles.Add(state.Player.Position);
        }

        return [.. tiles];
    }

    // The tile next to this one that way. A move that ends anywhere else had a fall in it.
    private static TilePosition Next(TilePosition tile, MoveKind way) => way switch
    {
        MoveKind.Left => tile with { Column = tile.Column - 1 },
        MoveKind.Right => tile with { Column = tile.Column + 1 },
        MoveKind.Up => tile with { Row = tile.Row - 1 },
        _ => tile with { Row = tile.Row + 1 },
    };

    private static MoveKind Reverse(MoveKind way) => way switch
    {
        MoveKind.Left => MoveKind.Right,
        MoveKind.Right => MoveKind.Left,
        MoveKind.Up => MoveKind.Down,
        _ => MoveKind.Up,
    };
}
