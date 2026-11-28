namespace C64Bot.LodeRunner;

/// <summary>
/// A level's regions: groups of places the player can get between, both ways, without digging, and the falls that take
/// him from one region down into another.
/// </summary>
/// <remarks>
/// <para>
/// Only ladders take him up. Everything else that changes his height takes him down: walking off an edge, letting go
/// of a rope, a trap brick, a hole. So without digging, a level falls apart into regions, and in each he can get from
/// any place to any other and back. Between regions there are only falls, and once he has taken one, he can't get
/// back without digging: a way back up would have made the two one region.
/// </para>
/// <para>
/// A region that no fall leads into and none leads out of is a box: only digging gets him into it or out of it, unless
/// he starts there. A region falls lead into but none lead out of is a well: he can fall in, but only digging gets him
/// out. The regions come from the level graph (<see cref="LevelGraph"/>), so they hold for the level without holes,
/// while he takes the gold, until the exit ladders appear.
/// </para>
/// </remarks>
public sealed class Regions
{
    private readonly Dictionary<TilePosition, Region> _regionOf = [];

    /// <param name="state">
    /// The level's state at its start: its tiles, and where he starts, which is never a box. The holes and the gold
    /// left don't matter.
    /// </param>
    /// <exception cref="NotSupportedException">The level has guards, which the rules don't have yet.</exception>
    public Regions(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var graph = new LevelGraph(state);
        var steps = Steps(graph);
        var groups = Groups(graph.Places, steps);

        // Numbered from the top left, by the first place of each in reading order.
        var ordered = groups
            .Select(group => group.OrderBy(Reading).ToList())
            .OrderBy(group => Reading(group[0]))
            .ToList();
        var regions = new List<Region>();
        for (var i = 0; i < ordered.Count; i++)
        {
            var region = new Region(i + 1, ordered[i]);
            regions.Add(region);
            foreach (var place in ordered[i])
                _regionOf[place] = region;
        }

        All = regions;
        var falls = steps
            .Where(step => _regionOf[step.From] != _regionOf[step.To])
            .DistinctBy(step => (step.From, step.To))
            .Select(step => new Fall(_regionOf[step.From], _regionOf[step.To], step.From, step.To, step.Through))
            .ToList();
        foreach (var fall in falls)
        {
            fall.From.AddFallOut(fall);
            fall.To.AddFallIn(fall);
        }

        Falls = falls;
        FallsWithin =
        [
            .. steps
                .Where(step => _regionOf[step.From] == _regionOf[step.To] && step.Through.Count > 0)
                .DistinctBy(step => (step.From, step.To))
                .Select(step => new Fall(_regionOf[step.From], _regionOf[step.To], step.From, step.To, step.Through)),
        ];
        Start = Where(state);
        foreach (var region in regions)
        {
            region.IsBox = region.FallsIn.Count == 0 && region.FallsOut.Count == 0 && region != Start;
            region.IsWell = region.FallsIn.Count > 0 && region.FallsOut.Count == 0;
        }
    }

    /// <summary>
    /// The regions, numbered from 1, the one with the top-left place first, in that order.
    /// </summary>
    public IReadOnlyList<Region> All { get; }

    /// <summary>
    /// The falls from one region down into another, each from the place he leaves to the place he lands.
    /// </summary>
    public IReadOnlyList<Fall> Falls { get; }

    /// <summary>
    /// The falls inside regions, from one place of a region to another, where he can get back up: off an edge, or
    /// letting go of a rope, onto a floor with a ladder back up. Gold in the air on them belongs to the region.
    /// </summary>
    public IReadOnlyList<Fall> FallsWithin { get; }

    /// <summary>
    /// The region he starts in, or lands in first if he starts in the air.
    /// </summary>
    public Region? Start { get; }

    /// <summary>
    /// Gives the region a place is in, or null if it isn't a place: a tile where nothing holds him.
    /// </summary>
    public Region? Of(TilePosition place) => _regionOf.GetValueOrDefault(place);

    /// <summary>
    /// Gives the region he's in, or, while he's in the air, the one where he lands. Null if he lands where nothing
    /// holds him without holes, as in a hole.
    /// </summary>
    public Region? Where(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.Player.Falling && Of(state.Player.Position) is { } region)
            return region;

        var fall = Move.AllFrom(state).FirstOrDefault(move => move.Kind == MoveKind.Fall);
        return fall is null ? null : Of(fall.End.Player.Position);
    }

    // Every move along the graph's runs, from the place where it starts to the place where it ends, with the tiles he
    // passes that aren't places, where he falls.
    private static List<(TilePosition From, TilePosition To, IReadOnlyList<TilePosition> Through)> Steps(LevelGraph graph)
    {
        var steps = new List<(TilePosition, TilePosition, IReadOnlyList<TilePosition>)>();
        foreach (var place in graph.Places)
        {
            foreach (var run in graph.RunsFrom(place))
            {
                var at = place;
                for (var i = 0; i < run.Moves.Count; i++)
                {
                    var end = run.Moves[i].End;
                    if (end.Completed || !graph.IsPlace(end.Player.Position))
                        break;

                    steps.Add((at, end.Player.Position, [.. run.TilesOn(i).Where(tile => !graph.IsPlace(tile))]));
                    at = end.Player.Position;
                }
            }
        }

        return steps;
    }

    // The places in groups he can get between both ways: the strongly connected parts of the graph of steps, found
    // by Tarjan's algorithm.
    private static List<List<TilePosition>> Groups(
        IEnumerable<TilePosition> places,
        List<(TilePosition From, TilePosition To, IReadOnlyList<TilePosition> Through)> steps)
    {
        var next = places.ToDictionary(place => place, _ => new List<TilePosition>());
        foreach (var (from, to, _) in steps)
            next[from].Add(to);

        var index = new Dictionary<TilePosition, int>();
        var lowest = new Dictionary<TilePosition, int>();
        var stack = new Stack<TilePosition>();
        var onStack = new HashSet<TilePosition>();
        var groups = new List<List<TilePosition>>();
        foreach (var place in next.Keys.OrderBy(Reading))
        {
            if (!index.ContainsKey(place))
                Visit(place);
        }

        return groups;

        // Numbers the place, follows its steps, and when it's the first of its group to be reached, takes the group off
        // the stack.
        void Visit(TilePosition place)
        {
            var number = index.Count;
            index[place] = number;
            lowest[place] = number;
            stack.Push(place);
            onStack.Add(place);
            foreach (var to in next[place])
            {
                if (!index.ContainsKey(to))
                {
                    Visit(to);
                    lowest[place] = Math.Min(lowest[place], lowest[to]);
                }
                else if (onStack.Contains(to))
                {
                    lowest[place] = Math.Min(lowest[place], index[to]);
                }
            }

            if (lowest[place] != index[place])
                return;

            var group = new List<TilePosition>();
            TilePosition taken;
            do
            {
                taken = stack.Pop();
                onStack.Remove(taken);
                group.Add(taken);
            }
            while (taken != place);
            groups.Add(group);
        }
    }

    private static (int Row, int Column) Reading(TilePosition tile) => (tile.Row, tile.Column);
}

/// <summary>
/// A region of a level (see <see cref="Regions"/>): places the player can get between, both ways, without digging.
/// </summary>
public sealed class Region
{
    private readonly List<Fall> _fallsIn = [];
    private readonly List<Fall> _fallsOut = [];

    internal Region(int number, IReadOnlyList<TilePosition> places)
    {
        Number = number;
        Places = places;
    }

    /// <summary>
    /// The region's number, from 1, the one with the top-left place first.
    /// </summary>
    public int Number { get; }

    /// <summary>
    /// The region's places, in reading order.
    /// </summary>
    public IReadOnlyList<TilePosition> Places { get; }

    public IReadOnlyList<Fall> FallsIn => _fallsIn;

    public IReadOnlyList<Fall> FallsOut => _fallsOut;

    /// <summary>
    /// Whether only digging gets him into it or out of it: no fall leads in or out, and he doesn't start there.
    /// </summary>
    public bool IsBox { get; internal set; }

    /// <summary>
    /// Whether he can fall into it, but only digging gets him out: falls lead in, none lead out.
    /// </summary>
    public bool IsWell { get; internal set; }

    public override string ToString() => $"Region {Number}, {Places.Count} places";

    internal void AddFallIn(Fall fall) => _fallsIn.Add(fall);

    internal void AddFallOut(Fall fall) => _fallsOut.Add(fall);
}

/// <summary>
/// A fall from one region down into another (see <see cref="Regions"/>): walking off an edge, letting go of a rope, or
/// through a trap brick, from the place he leaves to the place he lands.
/// </summary>
/// <param name="Through">The tiles he falls through on the way, which may have gold; none when he drops straight onto
/// the tile below.</param>
public sealed record Fall(Region From, Region To, TilePosition Start, TilePosition End, IReadOnlyList<TilePosition> Through);
