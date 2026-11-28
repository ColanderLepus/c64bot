using System.Diagnostics;
using C64Bot.Libretro;
using C64Bot.LodeRunner;
using C64Bot.Tools;
using Region = C64Bot.LodeRunner.Region;

// Tools for looking at the game outside the window:
//   picture <file>    turns a level or a state written as text (see LevelPicture) into a picture: the same name,
//                     ending in .png, next to the text. Nothing is run.
//   regions <level> [<last>]
//                     works out the regions of the level, or of each level from the first to the last, without its
//                     guards, and saves a picture of them as pictures\regions\level<level>.png under the folder it's
//                     run in, with a line about each level, and for a single level one about each region.
//   pits <level> [<last>]
//                     the same, with the pits between the regions, in pictures\pits, and for a single level a line
//                     about each pit.
//   map <level> [<last>]
//                     the level's map, in pictures\map: a picture of it as regions with the falls and pits between
//                     them (level<level>.png), and of the level with its regions and pits (level<level>-pits.png), with
//                     a line about each level, and for a single level where its gold is.
const string CorePath = @"C:\Tools\C64\libretro\vice_x64sc_libretro.dll";
const string DiskPath = @"C:\Emulation\ROMs\C64\Lode Runner.d64";

if (args is ["picture", var textFile])
{
    var png = Path.ChangeExtension(textFile, ".png");
    File.WriteAllBytes(png, LevelPicture.Png(File.ReadAllText(textFile)));
    Console.WriteLine($"Picture in {Path.GetFullPath(png)}");
    return;
}

if (args is [var command and ("regions" or "pits" or "map"), var firstText, .. var rest] && int.TryParse(firstText, out var first)
    && (rest is [] ? first : int.TryParse(rest[0], out var given) ? given : 0) is var last
    && first >= 1 && last >= first && last <= Level.MaxNumber)
{
    var withPits = command == "pits";
    var withMap = command == "map";
    var folder = Path.Combine("pictures", command);
    Directory.CreateDirectory(folder);
    using var core = C64Core.Load(CorePath, DiskPath, Path.GetDirectoryName(CorePath)!, joystickPort: 2);
    var starter = GameStarter.Start(core, unlimitedLives: true);
    var levels = new LevelDisk(DiskImage.Load(DiskPath));
    for (var number = first; number <= last; number++)
    {
        starter.StartLevel(levels[number].WithoutGuards());
        GameState? state = null;
        for (var frame = 0; frame < 1200 && state is not { Alive: true, Completed: false }; frame++)
        {
            core.RunFrame();
            GameState.TryRead(core.SystemRam, out state);
        }

        if (state is null)
        {
            Console.WriteLine($"Level {number} wasn't set up.");
            continue;
        }

        if (withMap)
        {
            var mapClock = Stopwatch.StartNew();
            var map = new LevelMap(state);
            var mapTime = mapClock.ElapsedMilliseconds;
            MapPicture.Save(map, number, Path.Combine(folder, $"level{number}.png"));
            RegionPicture.Save(state, map.Regions, number, Path.Combine(folder, $"level{number}-pits.png"), map.Pits);
            Console.WriteLine(DescribeMap(number, map, state.Level, mapTime));
            if (first == last)
            {
                foreach (var region in map.Regions.All.Where(region => map.GoldIn(region).Count > 0))
                    Console.WriteLine($"  Region {region.Number}: gold {string.Join(' ', map.GoldIn(region).Select(Name))}.");
                foreach (var fall in map.Regions.Falls.Where(fall => map.GoldOn(fall).Count > 0))
                {
                    Console.WriteLine(
                        $"  Fall from {Name(fall.Start)} (region {fall.From.Number}) to {Name(fall.End)} (region " +
                        $"{fall.To.Number}): gold {string.Join(' ', map.GoldOn(fall).Select(Name))}.");
                }

                for (var i = 0; i < map.Pits.Count; i++)
                    Console.WriteLine($"  {DescribePit(RegionPicture.Letter(i), map.Pits[i])}");
            }

            continue;
        }

        var clock = Stopwatch.StartNew();
        var regions = new Regions(state);
        var time = clock.ElapsedMilliseconds;
        clock.Restart();
        var pits = withPits ? Pit.AllIn(state, regions) : null;
        var pitTime = clock.ElapsedMilliseconds;
        RegionPicture.Save(state, regions, number, Path.Combine(folder, $"level{number}.png"), pits);
        Console.WriteLine(
            $"Level {number}: {Count(regions.All.Count, "region")} ({Count(regions.All.Count(region => region.IsBox), "box")}, " +
            $"{Count(regions.All.Count(region => region.IsWell), "well")}), {Count(regions.Falls.Count, "fall")} between " +
            $"them, he starts in region {regions.Start?.Number.ToString() ?? "none"}; {time} ms" +
            (pits is null ? "." : $"; {Count(pits.Count, "pit")} in {pitTime} ms."));
        if (first == last)
        {
            foreach (var region in regions.All)
                Console.WriteLine($"  {Describe(region, state.Level)}");

            for (var i = 0; i < (pits?.Count ?? 0); i++)
                Console.WriteLine($"  {DescribePit(RegionPicture.Letter(i), pits![i])}");
        }
    }

    Console.WriteLine($"Pictures in {Path.GetFullPath(folder)}");
    return;
}

Console.WriteLine(
    $"Use: picture <text file>, or regions, pits or map <level> [<last level>] with levels from 1 to {Level.MaxNumber}.");

// A line about a level's map: its regions, falls and pits, where its gold is, and which regions lead out.
static string DescribeMap(int number, LevelMap map, Level level, long time)
{
    var regions = map.Regions;
    var gold = Enumerable.Range(0, Level.Height)
        .SelectMany(row => Enumerable.Range(0, Level.Width).Select(column => new TilePosition(column, row)))
        .Where(tile => level[tile] == Tile.Gold)
        .ToList();
    var inRegions = regions.All.SelectMany(map.GoldIn).ToHashSet();
    var onFalls = regions.Falls.SelectMany(map.GoldOn).Where(tile => !inRegions.Contains(tile)).ToHashSet();
    var onPits = map.Pits.SelectMany(pit => pit.Gold)
        .Where(tile => !inRegions.Contains(tile) && !onFalls.Contains(tile)).ToHashSet();
    var leading = regions.All.Where(map.LeadsOut).Select(region => region.Number);
    return $"Level {number}: {Count(regions.All.Count, "region")}, {Count(regions.Falls.Count, "fall")}, " +
        $"{Count(map.Pits.Count, "pit")}; {gold.Count} gold: {inRegions.Count} in regions, {onFalls.Count} on falls " +
        $"only, {onPits.Count} on pits only, {gold.Count - inRegions.Count - onFalls.Count - onPits.Count} elsewhere; " +
        $"{map.OutOfReach.Count} out of reach" +
        $"{(map.OutOfReach.Count > 0 ? $" ({string.Join(' ', map.OutOfReach.Select(Name))})" : "")}; " +
        $"out from {(leading.Any() ? string.Join(", ", leading) : "none")}; {time} ms.";
}

// A tile as the pictures name it: its row's letter, then its column.
static string Name(TilePosition tile) => $"{(char)('A' + tile.Row)}{tile.Column}";

static string DescribePit(string letter, Pit pit) =>
    $"Pit {letter}: region {pit.From.Number}{string.Concat(pit.Through.Select(region => $" > {region.Number}"))} > " +
    $"{pit.To.Number}, {Count(pit.Digs.Count, "hole")}, {pit.Passes} passes: " +
    $"{string.Join(", ", pit.Digs.Select(dig => $"{Name(dig.Hole)} from {Name(dig.From)}"))}, landing at {Name(pit.Landing)}" +
    $"{(pit.Gold.Count > 0 ? $"; gold {string.Join(' ', pit.Gold.Select(Name))}" : "")}.";

// So many of a thing, as in "1 box" or "3 boxes".
static string Count(int count, string thing) =>
    count == 1 ? $"1 {thing}" : $"{count} {thing}{(thing.EndsWith('x') ? "es" : "s")}";

static string Describe(Region region, Level level)
{
    var gold = region.Places.Where(place => level[place] == Tile.Gold).Select(Name).ToList();
    var kind = region.IsBox ? ", a box" : region.IsWell ? ", a well" : "";
    return $"Region {region.Number}: {Count(region.Places.Count, "place")} from {Name(region.Places[0])}{kind}" +
        $"{(gold.Count > 0 ? $"; gold {string.Join(' ', gold)}" : "")}" +
        $"; falls in from {Numbers(region.FallsIn.Select(fall => fall.From))}" +
        $"; falls out to {Numbers(region.FallsOut.Select(fall => fall.To))}.";

    static string Numbers(IEnumerable<Region> regions) =>
        regions.Select(region => region.Number).Distinct().Order() is var numbers && numbers.Any()
            ? string.Join(", ", numbers)
            : "none";
}
