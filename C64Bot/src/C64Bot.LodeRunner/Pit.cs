namespace C64Bot.LodeRunner;

/// <summary>
/// A pit: holes the player digs one after another to get from one region of a level down into another (see
/// <see cref="Regions"/>), worked out from below and played by the game's rules.
/// </summary>
/// <remarks>
/// <para>
/// He drops out of a pit through its bottom hole, the last he digs, and lands below; or, where something under the
/// bottom hole holds him, he drops into it and steps out of it to one side, or climbs down the ladder under it. He can
/// only dig a brick with the
/// tile above it open, standing diagonally above it where something holds him: a floor, a ladder, a rope, or a hole
/// with a floor under it. So from the bottom hole up, each hole needs the tile above it open, which may be another
/// hole, and somewhere to stand, which may be another hole too, whose floor is dug only after. The pit is complete when
/// all its holes have what they need. Every choice of where he stands is tried, and gold doesn't stop a pit, since he
/// takes it first.
/// </para>
/// <para>
/// The digs go in the order their needs give: the hole above and the one he stands in before, the floor he stands on
/// after, the bottom hole last, and otherwise the highest first. The game's rules then play the pit from where its
/// first dig is made: a walk to where he digs each hole, taking any gold above it first, the dig, and at the end a step
/// over the bottom hole, which drops him through it or into it, and out of it to the side if that's the way. Only a pit
/// that plays to the end counts, which rules out, for
/// example, one whose holes close too soon. A pit can lead through other regions, such as a box whose wall it opens
/// from outside, and he can step aside from one of its holes into a box beside it for its gold.
/// </para>
/// </remarks>
public sealed class Pit
{
    // More holes than a pit worth digging has: holes close after 180 passes, and a dig takes 13 of them.
    private const int MaxHoles = 10;

    // Bigger pits through the same bottom hole than the smallest that works are only looked at up to this many more
    // holes, for ways from other regions.
    private const int MoreHoles = 2;

    // How many steps of trying orders of the digs a pit gets before it's given up.
    private const int MaxTries = 200;

    private Pit(Region from, IReadOnlyList<Region> through, Region to, IReadOnlyList<PitDig> digs, TilePosition landing,
        IReadOnlyList<Move> moves, IReadOnlyList<TilePosition> gold)
    {
        From = from;
        Through = through;
        To = to;
        Digs = digs;
        Landing = landing;
        Moves = moves;
        Gold = gold;
    }

    /// <summary>
    /// The region he digs the first hole from.
    /// </summary>
    public Region From { get; }

    /// <summary>
    /// The regions he goes through on the way, in order, such as a box the pit opens.
    /// </summary>
    public IReadOnlyList<Region> Through { get; }

    /// <summary>
    /// The region he lands in.
    /// </summary>
    public Region To { get; }

    /// <summary>
    /// The holes in the order he digs them, each with the tile he stands on to dig it; the bottom hole last.
    /// </summary>
    public IReadOnlyList<PitDig> Digs { get; }

    public TilePosition Landing { get; }

    /// <summary>
    /// The moves, worked out by the game's rules from the middle of the tile where he digs the first hole, in the level
    /// as it is at its start: the walks, the digs, and the drop.
    /// </summary>
    public IReadOnlyList<Move> Moves { get; }

    /// <summary>
    /// The gold he takes on the way.
    /// </summary>
    public IReadOnlyList<TilePosition> Gold { get; }

    public int Passes => Moves.Sum(move => move.Passes.Count);

    /// <summary>
    /// Works out the pits that lead from one region of the level into another, through any others: for each such way,
    /// the one with the fewest holes.
    /// </summary>
    /// <param name="state">The level at its start, with its gold.</param>
    /// <param name="regions">The level's regions, from that state.</param>
    public static IReadOnlyList<Pit> AllIn(GameState state, Regions regions)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(regions);
        var level = state.Level;
        var bottoms = new List<(TilePosition Bottom, TilePosition Landing, MoveKind? Exit)>();
        for (var row = 0; row < Level.Height; row++)
        {
            for (var column = 0; column < Level.Width; column++)
            {
                var bottom = new TilePosition(column, row);
                if (level[bottom] != Tile.Brick)
                    continue;

                // A ladder right under the bottom hole holds him in it: he climbs down onto it.
                var under = bottom with { Row = bottom.Row + 1 };
                var onALadder = under.Row < Level.Height && level[under] == Tile.Ladder;
                if (onALadder && regions.Of(under) is not null)
                    bottoms.Add((bottom, under, MoveKind.Down));

                if (!onALadder && Below(bottom) is { } landing)
                {
                    bottoms.Add((bottom, landing, null));
                }
                else
                {
                    // He'd stand in the bottom hole: the ways out of it to the sides.
                    foreach (var exit in (MoveKind[])[MoveKind.Left, MoveKind.Right])
                    {
                        var side = bottom with { Column = bottom.Column + (exit == MoveKind.Left ? -1 : 1) };
                        if (side.Column is >= 0 and < Level.Width && level[side] is not (Tile.Brick or Tile.Solid)
                            && (regions.Of(side) is not null ? side : Below(side)) is { } outside)
                        {
                            bottoms.Add((bottom, outside, exit));
                        }
                    }
                }
            }
        }

        // The smallest pits first, so that the first pit found for a way has the fewest holes.
        var pits = new Dictionary<string, Pit>();
        var smallest = new Dictionary<TilePosition, int>();
        for (var size = 1; size <= MaxHoles; size++)
        {
            foreach (var (bottom, landing, exit) in bottoms)
            {
                if (smallest.TryGetValue(bottom, out var fewest) && size > fewest + MoreHoles)
                    continue;

                foreach (var plan in Plans(level, bottom, landing, exit, size))
                {
                    if (TryAll(plan))
                        smallest.TryAdd(bottom, size);
                }
            }
        }

        return
        [
            .. pits.Values
                .OrderBy(pit => pit.From.Number)
                .ThenBy(pit => pit.To.Number)
                .ThenBy(pit => pit.Through.Count)
                .ThenBy(pit => string.Join(' ', pit.Through.Select(region => region.Number))),
        ];

        // Plays the plan from each hole it can start with, where a place holds him, unless a pit for that way is known;
        // and again stepping aside into a box beside it for its gold. Whether any of them played.
        bool TryAll(Plan plan)
        {
            var to = regions.Of(plan.Landing)!;
            var before = Before(plan)!;
            var played = false;
            for (var first = 0; first < plan.Holes.Count; first++)
            {
                var stand = plan.Stands[plan.Holes[first]];
                if (before[first] != 0 || regions.Of(stand) is not { } from)
                    continue;

                // The way it would be, from where he stands and the gold on the way, before it's played.
                var others = plan.Stands.Values
                    .Select(regions.Of)
                    .OfType<Region>()
                    .Where(region => region != from && region != to)
                    .Distinct()
                    .ToList();
                var gold = GoldOfItsOwn(from, GoldOnTheWay(plan));
                if ((from == to && others.Count == 0 && gold.Count == 0) || pits.ContainsKey(Key(from, others, to, gold)))
                    continue;

                var start = LevelGraph.StateAt(state, level, stand);
                if (Play(start, plan, first, regions, []) is not { } pit)
                    continue;

                played = true;
                Keep(pit);
                var aside = BoxGoldBeside(plan, pit);
                if (aside.Count > 0 && Play(start, plan, first, regions, aside) is { } stepping)
                    Keep(stepping);
            }

            return played;
        }

        // A pit is a way of its own if it leads elsewhere, or takes gold he can't walk to from where it starts.
        void Keep(Pit pit)
        {
            var gold = GoldOfItsOwn(pit.From, pit.Gold);
            if (pit.From != pit.To || pit.Through.Count > 0 || gold.Count > 0)
                pits.TryAdd(Key(pit.From, pit.Through, pit.To, gold), pit);
        }

        // Of the gold, what he can't walk to in the region: not on its places, nor in the air on a fall inside it.
        List<TilePosition> GoldOfItsOwn(Region from, IEnumerable<TilePosition> gold) =>
        [
            .. gold
                .Where(tile => regions.Of(tile) != from
                    && !regions.FallsWithin.Any(fall => fall.From == from && fall.Through.Contains(tile)))
                .Distinct()
                .OrderBy(tile => (tile.Row, tile.Column)),
        ];

        // The gold the plan would take: where he stands, above the holes, and below the bottom hole down to where he
        // lands, or out to the side.
        IEnumerable<TilePosition> GoldOnTheWay(Plan plan)
        {
            var below = new List<TilePosition>();
            var way = plan.Exit is null ? plan.Bottom : plan.Bottom with { Column = plan.Landing.Column };
            for (var tile = way; tile.Row <= plan.Landing.Row; tile = tile with { Row = tile.Row + 1 })
                below.Add(tile);

            return plan.Stands.Values
                .Concat(plan.Holes.Select(Above))
                .Concat(below)
                .Where(tile => tile.Row >= 0 && level[tile] == Tile.Gold);
        }

        // The gold in boxes the pit doesn't go through, where he can step aside from one of its holes, on its row.
        List<TilePosition> BoxGoldBeside(Plan plan, Pit pit) =>
        [
            .. plan.Holes
                .SelectMany(hole => (TilePosition[])[hole with { Column = hole.Column - 1 }, hole with { Column = hole.Column + 1 }])
                .Where(tile => regions.Of(tile) is { IsBox: true } box && !pit.Through.Contains(box))
                .SelectMany(tile => regions.Of(tile)!.Places)
                .Where(place => level[place] == Tile.Gold)
                .Distinct(),
        ];

        // Where he lands, falling from below the tile; null if something below it holds him there.
        TilePosition? Below(TilePosition top)
        {
            for (var tile = top with { Row = top.Row + 1 }; tile.Row < Level.Height; tile = tile with { Row = tile.Row + 1 })
            {
                if (regions.Of(tile) is not null)
                    return tile;

                if (level[tile] is Tile.Brick or Tile.Solid)
                    return null;
            }

            return null;
        }
    }

    public override string ToString() =>
        $"Pit from region {From.Number}{string.Concat(Through.Select(region => $" through {region.Number}"))} to " +
        $"{To.Number}: {string.Join(", ", Digs.Select(dig => $"{dig.Hole} from {dig.From}"))}";

    private static string Key(Region from, IEnumerable<Region> through, Region to, IEnumerable<TilePosition> gold) =>
        $"{from.Number}>{string.Join(',', through.Select(region => region.Number))}>{to.Number}|{string.Join(' ', gold)}";

    private static TilePosition Above(TilePosition tile) => tile with { Row = tile.Row - 1 };

    // Every pit of this many holes out through the bottom hole, worked out from below: each hole needs the tile above
    // it open, a brick there being another hole, and somewhere diagonally above it to stand, either something that holds
    // him or another hole with a floor under it. A choice that needs two holes each dug before the other is dropped.
    private static List<Plan> Plans(Level level, TilePosition bottom, TilePosition landing, MoveKind? exit, int size)
    {
        var plans = new List<Plan>();
        var holes = new List<TilePosition> { bottom };
        var stands = new Dictionary<TilePosition, TilePosition>();
        Assign(0);
        return plans;

        // Gives the holes from this one on the tile above them and where he stands, trying each choice in turn; the
        // holes those add get theirs in turn.
        void Assign(int next)
        {
            if (holes.Count > size || Before(new Plan(bottom, landing, exit, holes, stands)) is null)
                return;

            if (next == holes.Count)
            {
                if (holes.Count == size)
                    plans.Add(new Plan(bottom, landing, exit, [.. holes], new(stands)));
                return;
            }

            var hole = holes[next];
            var above = Above(hole);
            var added = holes.Count;
            if (IsBrick(above))
            {
                if (!holes.Contains(above))
                    holes.Add(above);
            }
            else if (!IsIn(above) || level[above] is not (Tile.Empty or Tile.Gold))
            {
                return;
            }

            foreach (var side in (int[])[-1, 1])
            {
                var stand = new TilePosition(hole.Column + side, hole.Row - 1);
                if (!IsIn(stand))
                    continue;

                var floor = stand with { Row = hole.Row };
                var isNew = false;
                if (IsBrick(stand))
                {
                    if (!IsFloor(floor))
                        continue;

                    if (!holes.Contains(stand))
                    {
                        holes.Add(stand);
                        isNew = true;
                    }
                }
                else if (level[stand] is not (Tile.Ladder or Tile.Rope)
                    && (level[stand] is not (Tile.Empty or Tile.Gold) || !IsFloor(floor)))
                {
                    continue;
                }

                stands[hole] = stand;
                Assign(next + 1);
                stands.Remove(hole);
                if (isNew)
                    holes.RemoveAt(holes.Count - 1);
            }

            holes.RemoveRange(added, holes.Count - added);
        }

        bool IsBrick(TilePosition tile) => IsIn(tile) && level[tile] == Tile.Brick;

        bool IsFloor(TilePosition tile) =>
            tile.Row >= Level.Height || (IsIn(tile) && level[tile] is Tile.Brick or Tile.Solid or Tile.Ladder);

        static bool IsIn(TilePosition tile) => tile.Column is >= 0 and < Level.Width && tile.Row is >= 0 and < Level.Height;
    }

    // For each hole, by where it is in the plan, the holes to dig before it, as bits: the one above it, the one he
    // stands in, and for the bottom hole all the others; and the hole he stands on, after it. Null if that goes round in
    // a circle.
    private static int[]? Before(Plan plan)
    {
        var holes = plan.Holes;
        var before = new int[holes.Count];
        foreach (var (hole, stand) in plan.Stands)
        {
            var at = holes.IndexOf(hole);
            var above = holes.IndexOf(Above(hole));
            var standing = holes.IndexOf(stand);
            var floor = holes.IndexOf(stand with { Row = hole.Row });
            if (above >= 0)
                before[at] |= 1 << above;
            if (standing >= 0)
                before[at] |= 1 << standing;
            if (floor >= 0)
                before[floor] |= 1 << at;
        }

        var bottom = holes.IndexOf(plan.Bottom);
        for (var i = 0; i < holes.Count; i++)
        {
            if (i != bottom)
                before[bottom] |= 1 << i;
        }

        var dug = 0;
        for (var round = 0; round < holes.Count; round++)
        {
            var next = -1;
            for (var i = 0; i < holes.Count && next < 0; i++)
            {
                if ((dug & (1 << i)) == 0 && (before[i] & ~dug) == 0)
                    next = i;
            }

            if (next < 0)
                return null;

            dug |= 1 << next;
        }

        return before;
    }

    // The plan played by the game's rules from where he digs the first hole: in an order the needs allow, highest first,
    // he walks to where he digs each hole, first to any gold above it, and digs it; at the end he takes the gold he
    // steps aside for, goes back to where he dug the bottom hole, and steps over it. If a move doesn't go as planned,
    // another order is tried. Null if none plays to the end.
    private static Pit? Play(GameState start, Plan plan, int first, Regions regions, IReadOnlyList<TilePosition> aside)
    {
        var holes = plan.Holes;
        var before = Before(plan)!;
        var moves = new List<Move>();
        var order = new List<TilePosition>();
        var tries = MaxTries;
        if (Next(start, 0) is not { } end)
            return null;

        var visited = new List<Region> { regions.Of(plan.Stands[holes[first]])! };
        foreach (var move in moves)
        {
            if (regions.Of(move.End.Player.Position) is { } region && region != visited[^1])
                visited.Add(region);
        }

        var (from, to) = (visited[0], regions.Of(plan.Landing)!);
        var gold = Enumerable.Range(0, Level.Height)
            .SelectMany(row => Enumerable.Range(0, Level.Width).Select(column => new TilePosition(column, row)))
            .Where(tile => start.Level[tile] == Tile.Gold && end.Level[tile] != Tile.Gold)
            .ToList();
        return new Pit(
            from,
            [.. visited.Skip(1).Where(region => region != from && region != to).Distinct()],
            to,
            [.. order.Select(hole => new PitDig(hole, plan.Stands[hole]))],
            plan.Landing,
            moves,
            gold);

        GameState? Next(GameState state, int dug)
        {
            if (--tries < 0)
                return null;

            if (dug == (1 << holes.Count) - 1)
                return Finish(state);

            var choices = Enumerable.Range(0, holes.Count)
                .Where(i => (dug & (1 << i)) == 0 && (before[i] & ~dug) == 0 && (dug != 0 || i == first))
                .OrderBy(i => holes[i].Row)
                .ThenBy(i => Math.Abs(holes[i].Column - plan.Bottom.Column));
            foreach (var i in choices)
            {
                var (hole, stand) = (holes[i], plan.Stands[holes[i]]);
                var count = moves.Count;
                if (WalkTo(state, Above(hole), onlyForGold: true) is { } there
                    && WalkTo(there, stand, onlyForGold: false) is { } atStand
                    && Move.AllFrom(atStand).FirstOrDefault(move => move.Kind == DigTowards(stand, hole)) is { End.Alive: true } dig
                    && dig.End.Holes.Any(open => open.Position == hole))
                {
                    moves.Add(dig);
                    order.Add(hole);
                    if (Next(dig.End, dug | (1 << i)) is { } done)
                        return done;

                    order.RemoveAt(order.Count - 1);
                }

                moves.RemoveRange(count, moves.Count - count);
            }

            return null;
        }

        // The gold stepped aside for, back to where he dug the bottom hole, and the step over it that drops him to
        // where he lands.
        GameState? Finish(GameState state)
        {
            var count = moves.Count;
            foreach (var gold in aside)
            {
                if (WalkTo(state, gold, onlyForGold: false) is not { } there)
                    return Undo();

                state = there;
            }

            var from = plan.Stands[plan.Bottom];
            var over = from.Column > plan.Bottom.Column ? MoveKind.Left : MoveKind.Right;
            if (WalkTo(state, from, onlyForGold: false) is not { } atStand
                || Move.AllFrom(atStand).FirstOrDefault(move => move.Kind == over) is not { End.Alive: true } drop)
            {
                return Undo();
            }

            moves.Add(drop);
            var landed = drop.End;
            if (plan.Exit is { } exit)
            {
                // In the bottom hole, and out of it to the side.
                if (landed.Player.Position != plan.Bottom
                    || Move.AllFrom(landed).FirstOrDefault(move => move.Kind == exit) is not { End.Alive: true } outOf)
                {
                    return Undo();
                }

                moves.Add(outOf);
                landed = outOf.End;
            }

            return landed.Player.Position == plan.Landing ? landed : Undo();

            GameState? Undo()
            {
                moves.RemoveRange(count, moves.Count - count);
                return null;
            }
        }

        // Walks there and adds the moves; the state there, or null if he can't get there. Only for gold: there's
        // nothing to do unless there's gold on the tile.
        GameState? WalkTo(GameState state, TilePosition tile, bool onlyForGold)
        {
            if (onlyForGold && (tile.Row < 0 || state.Level[tile] != Tile.Gold))
                return state;

            if (Walk.To(state, tile) is not { } walk)
                return null;

            moves.AddRange(walk);
            return walk.Count > 0 ? walk[^1].End : state;
        }

        static MoveKind DigTowards(TilePosition stand, TilePosition hole) =>
            stand.Column > hole.Column ? MoveKind.DigLeft : MoveKind.DigRight;
    }

    // A pit as worked out from below, before it's played: its holes, where he stands to dig each, the bottom hole, where
    // he lands, and the way out of the bottom hole if he stays in it.
    private sealed record Plan(
        TilePosition Bottom,
        TilePosition Landing,
        MoveKind? Exit,
        List<TilePosition> Holes,
        Dictionary<TilePosition, TilePosition> Stands);
}

/// <summary>
/// A hole of a <see cref="Pit"/>, and the tile the player stands on to dig it.
/// </summary>
public readonly record struct PitDig(TilePosition Hole, TilePosition From);
