namespace C64Bot.LodeRunner;

// The quickest walk without digging, worked out move by move by the game's rules.
internal static class Walk
{
    // How many places a walk looks at before it gives up: more than a level has.
    private const int MaxPlaces = 6_000;

    // The moves to the middle of the tile, without digging or waiting; empty if he's there, null if he can't get there.
    // Gold on the way he takes, as the rules say.
    public static List<Move>? To(GameState start, TilePosition tile)
    {
        if (IsAt(start))
            return [];

        var seen = new HashSet<(TilePosition, int, int)> { Key(start) };
        var walks = new PriorityQueue<Step, int>();
        walks.Enqueue(new Step(start, null, null, 0), 0);
        while (walks.TryDequeue(out var step, out _) && seen.Count < MaxPlaces)
        {
            foreach (var move in Move.AllFrom(step.State))
            {
                if (move.Kind is MoveKind.DigLeft or MoveKind.DigRight or MoveKind.WaitForHole
                    || move.End.Completed || !move.End.Alive || !seen.Add(Key(move.End)))
                {
                    continue;
                }

                var next = new Step(move.End, step, move, step.Passes + move.Passes.Count);
                if (IsAt(move.End))
                    return next.Moves();

                walks.Enqueue(next, next.Passes);
            }
        }

        return null;

        bool IsAt(GameState state) => state.Player is { OffsetX: 0, OffsetY: 0 } player && player.Position == tile;

        static (TilePosition, int, int) Key(GameState state) =>
            (state.Player.Position, state.Player.OffsetX, state.Player.OffsetY);
    }

    private sealed record Step(GameState State, Step? Before, Move? Move, int Passes)
    {
        public List<Move> Moves()
        {
            var moves = new List<Move>();
            for (var step = this; step.Move is not null; step = step.Before!)
                moves.Add(step.Move);

            moves.Reverse();
            return moves;
        }
    }
}
