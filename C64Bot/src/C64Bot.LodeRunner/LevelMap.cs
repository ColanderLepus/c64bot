using C64Bot.Libretro;

namespace C64Bot.LodeRunner;

/// <summary>
/// A level's map: its regions, the falls and pits between them, where its gold is on them, and where he can get out at
/// the end, worked out once from the level at its start, for planning the whole level on it.
/// </summary>
/// <remarks>
/// <para>
/// The regions (<see cref="LodeRunner.Regions"/>) are where he can get about both ways without digging; falls take him
/// from one down into another without digging, and pits (<see cref="Pit"/>) by digging. Gold is either in a region, on
/// one of its places or in the air on a fall inside it, so he can take it while he's there; or in the air on a fall
/// between regions, taken on the way down; or taken only by a pit, such as gold under a brick or in a box. Gold he
/// can't get to that way from where he starts, by any falls and pits, is out of reach without the guards.
/// </para>
/// <para>
/// Once he has taken the last gold, the exit ladders appear, and he gets out by reaching the top row. A region leads
/// out if, with the exit ladders there, he can get from it to the top row without digging.
/// </para>
/// </remarks>
public sealed class LevelMap
{
    private readonly Level _level;
    private readonly Dictionary<Region, IReadOnlyList<TilePosition>> _gold;
    private readonly HashSet<Region> _leadingOut;

    /// <param name="state">The level at its start, with its gold and where he starts.</param>
    /// <exception cref="NotSupportedException">The level has guards, which the rules don't have yet.</exception>
    public LevelMap(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _level = state.Level;
        Regions = new Regions(state);
        Pits = Pit.AllIn(state, Regions);

        var gold = Enumerable.Range(0, Level.Height)
            .SelectMany(row => Enumerable.Range(0, Level.Width).Select(column => new TilePosition(column, row)))
            .Where(tile => state.Level[tile] == Tile.Gold)
            .ToList();
        _gold = Regions.All.ToDictionary(
            region => region,
            region => (IReadOnlyList<TilePosition>)
            [
                .. gold.Where(tile => Regions.Of(tile) == region
                    || (Regions.Of(tile) is null && Regions.FallsWithin.Any(fall => fall.From == region && fall.Through.Contains(tile)))),
            ]);
        // What he can get to from where he starts, by falls and pits, and the gold he can take there and on the way.
        var reached = new HashSet<Region>();
        var next = new Queue<Region>();
        if (Regions.Start is { } first && reached.Add(first))
            next.Enqueue(first);
        while (next.TryDequeue(out var region))
        {
            var onward = Regions.Falls.Where(fall => fall.From == region).Select(fall => fall.To)
                .Concat(Pits.Where(pit => pit.From == region).Select(pit => pit.To));
            foreach (var to in onward)
            {
                if (reached.Add(to))
                    next.Enqueue(to);
            }
        }

        var taken = reached.SelectMany(region => _gold[region])
            .Concat(Regions.Falls.Where(fall => reached.Contains(fall.From)).SelectMany(fall => fall.Through))
            .Concat(Pits.Where(pit => reached.Contains(pit.From)).SelectMany(pit => pit.Gold))
            .ToHashSet();
        OutOfReach = [.. gold.Where(tile => !taken.Contains(tile))];
        _leadingOut = LeadingOut(state);
    }

    public Regions Regions { get; }

    /// <summary>
    /// The pits between regions: for each way from one region, through any others, into another, the one with the
    /// fewest holes.
    /// </summary>
    public IReadOnlyList<Pit> Pits { get; }

    /// <summary>
    /// The gold he can't get to from where he starts by any falls and pits, which only the guards could bring him.
    /// </summary>
    public IReadOnlyList<TilePosition> OutOfReach { get; }

    /// <summary>
    /// Gives the gold in the region: on its places, or in the air on a fall inside it.
    /// </summary>
    public IReadOnlyList<TilePosition> GoldIn(Region region)
    {
        ArgumentNullException.ThrowIfNull(region);
        return _gold[region];
    }

    /// <summary>
    /// Gives the gold in the air on a fall, which he takes on the way down.
    /// </summary>
    public IReadOnlyList<TilePosition> GoldOn(Fall fall)
    {
        ArgumentNullException.ThrowIfNull(fall);
        return [.. fall.Through.Where(tile => _level[tile] == Tile.Gold)];
    }

    /// <summary>
    /// Whether, once the exit ladders are there, he can get from the region to the top row without digging, and so out.
    /// </summary>
    public bool LeadsOut(Region region)
    {
        ArgumentNullException.ThrowIfNull(region);
        return _leadingOut.Contains(region);
    }

    // The regions with a place from which, with the exit ladders there and no gold left, the level graph's moves get him
    // to the top row: worked back from the moves that end the level.
    private HashSet<Region> LeadingOut(GameState state)
    {
        // The game shows the exit ladders in the pass the last gold is taken.
        var exit = new GameState(
                state.Level, state.Player, state.Guards, [], state.Lives, state.Score, goldLeft: 0, alive: true,
                completed: false)
            .Next(Joystick.None);
        var graph = new LevelGraph(exit);
        var cameFrom = graph.Places.ToDictionary(place => place, _ => new List<TilePosition>());
        var outOf = new Queue<TilePosition>();
        var leading = new HashSet<TilePosition>();
        foreach (var place in graph.Places)
        {
            foreach (var run in graph.RunsFrom(place))
            {
                var at = place;
                foreach (var move in run.Moves)
                {
                    if (move.End.Completed)
                    {
                        if (leading.Add(at))
                            outOf.Enqueue(at);
                        break;
                    }

                    var end = move.End.Player.Position;
                    if (!graph.IsPlace(end))
                        break;

                    cameFrom[end].Add(at);
                    at = end;
                }
            }
        }

        while (outOf.TryDequeue(out var place))
        {
            foreach (var before in cameFrom[place])
            {
                if (leading.Add(before))
                    outOf.Enqueue(before);
            }
        }

        return [.. leading.Select(Regions.Of).OfType<Region>()];
    }
}
