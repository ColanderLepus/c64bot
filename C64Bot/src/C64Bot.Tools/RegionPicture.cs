using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using C64Bot.LodeRunner;
using Region = C64Bot.LodeRunner.Region;

namespace C64Bot.Tools;

// A picture of a level's regions: each in a colour of its own with its number, the falls between them as yellow arrows,
// a box's number on red and a well's on blue.
internal static class RegionPicture
{
    private const int Scale = 3;
    private const int LegendHeight = 64;

    // Muted, so the game's white pictures and the numbers stand out.
    private static readonly Color[] Palette =
    [
        .. new[]
        {
            0x2F7A3F, 0x1F6F80, 0x8A6C14, 0x46508C, 0x5E7A1E, 0x6A6A6A,
            0x7A4A7A, 0x2E5A82, 0x6E6A3A, 0x2E7A6A, 0x5A5A8A, 0x3E5A2E,
        }.Select(rgb => Color.FromArgb(rgb >> 16, (rgb >> 8) & 0xFF, rgb & 0xFF)),
    ];

    private static readonly Color BoxColour = Color.FromArgb(0xD0, 0x20, 0x20);
    private static readonly Color WellColour = Color.FromArgb(0x20, 0x60, 0xE0);

    // With pits, also their holes in yellow frames, a cyan line from where he stands to dig each hole, and each pit's
    // letter on its bottom hole.
    public static void Save(GameState state, Regions regions, int number, string path, IReadOnlyList<Pit>? pits = null)
    {
        using var level = new Bitmap(new MemoryStream(LevelPicture.Png(state, scale: Scale)));
        using var picture = new Bitmap(level.Width, level.Height + LegendHeight, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(picture);
        g.Clear(Color.Black);
        g.DrawImage(level, new Rectangle(0, 0, level.Width, level.Height));
        var colours = Colours(regions);
        foreach (var region in regions.All)
        {
            foreach (var place in region.Places)
                Tint(picture, place, colours[region]);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        foreach (var fall in regions.Falls)
        {
            foreach (var tile in fall.Through)
                Arrow(g, tile, 4);
            if (fall.Through.Count == 0)
                Arrow(g, fall.End, -6); // straight onto the tile below: on the line between them
        }

        if (pits is not null)
            DrawPits(g, pits);

        using var font = new Font("Arial", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        foreach (var region in regions.All)
            Number(g, state.Level, region, font);

        using var legend = new Font("Arial", 13, FontStyle.Regular, GraphicsUnit.Pixel);
        var top = level.Height + 6;
        g.DrawString(
            $"Level {number}: {regions.All.Count} regions, each a colour and a number: where he can get between both ways " +
            "without digging.",
            legend, Brushes.White, 8, top);
        g.DrawString("Yellow arrows: falls from one region into another.", legend, Brushes.White, 8, top + 18);
        var x = 8f;
        foreach (var (caption, colour) in new[]
        {
            ("Number on red: a box, which only digging gets him into and out of", BoxColour),
            ("on blue: a well, which only digging gets him out of", WellColour),
        })
        {
            using var brush = new SolidBrush(colour);
            g.FillRectangle(brush, x, top + 37, 14, 14);
            g.DrawString(caption, legend, Brushes.White, x + 18, top + 36);
            x += g.MeasureString(caption, legend).Width + 34;
        }

        picture.Save(path, ImageFormat.Png);
    }

    // The letter a pit has in the list and the picture: a to z, then aa and on.
    public static string Letter(int index) =>
        index < 26 ? ((char)('a' + index)).ToString() : $"{(char)('a' + index / 26 - 1)}{(char)('a' + index % 26)}";

    private static void DrawPits(Graphics g, IReadOnlyList<Pit> pits)
    {
        using var standPen = new Pen(Color.FromArgb(0x60, 0xE0, 0xE0), 2);
        foreach (var dig in pits.SelectMany(pit => pit.Digs))
        {
            var (from, to) = (Centre(dig.From), Centre(dig.Hole));
            g.DrawLine(standPen, from, new PointF(from.X + (to.X - from.X) * 0.6f, from.Y + (to.Y - from.Y) * 0.6f));
        }

        using var holePen = new Pen(Color.Yellow, 2);
        foreach (var hole in pits.SelectMany(pit => pit.Digs).Select(dig => dig.Hole).Distinct())
        {
            var (left, top, width, height) = LevelPicture.TileArea(hole, Scale);
            g.DrawRectangle(holePen, left + 2, top + 2, width - 4, height - 4);
        }

        using var font = new Font("Arial", 12, FontStyle.Bold, GraphicsUnit.Pixel);
        foreach (var group in pits.Select((pit, i) => (pit, i)).GroupBy(pair => pair.pit.Digs[^1].Hole))
        {
            var label = string.Join(",", group.Select(pair => Letter(pair.i)));
            var (left, top, width, height) = LevelPicture.TileArea(group.Key, Scale);
            var size = g.MeasureString(label, font);
            var (x, y) = (left + (width - size.Width) / 2, top + (height - size.Height) / 2);
            g.FillRectangle(Brushes.Black, x, y + 1, size.Width, size.Height - 2);
            g.DrawString(label, font, Brushes.Yellow, x, y);
        }
    }

    private static PointF Centre(TilePosition tile)
    {
        var (left, top, width, height) = LevelPicture.TileArea(tile, Scale);
        return new PointF(left + width / 2f, top + height / 2f);
    }

    // A colour for each region: each its own if there are enough, the biggest first; otherwise neighbours differ.
    private static Dictionary<Region, Color> Colours(Regions regions)
    {
        var bySize = regions.All.OrderByDescending(region => region.Places.Count).ToList();
        if (bySize.Count <= Palette.Length)
            return bySize.Select((region, i) => (region, i)).ToDictionary(pair => pair.region, pair => Palette[pair.i]);

        var colours = new Dictionary<Region, Color>();
        foreach (var region in bySize)
        {
            var used = region.Places
                .SelectMany(place => Around(place).Select(regions.Of))
                .Concat(region.FallsIn.Select(fall => fall.From))
                .Concat(region.FallsOut.Select(fall => fall.To))
                .Where(other => other is not null && other != region && colours.ContainsKey(other))
                .Select(other => colours[other!])
                .ToHashSet();
            colours[region] = Palette.FirstOrDefault(colour => !used.Contains(colour), Palette[region.Number % Palette.Length]);
        }

        return colours;
    }

    private static IEnumerable<TilePosition> Around(TilePosition tile) =>
        from column in new[] { tile.Column - 1, tile.Column, tile.Column + 1 }
        from row in new[] { tile.Row - 1, tile.Row, tile.Row + 1 }
        where column is >= 0 and < Level.Width && row is >= 0 and < Level.Height
        select new TilePosition(column, row);

    // Colours the black of the tile, so the game's pictures on it still show.
    private static void Tint(Bitmap picture, TilePosition tile, Color colour)
    {
        var (left, top, width, height) = LevelPicture.TileArea(tile, Scale);
        for (var y = top; y < top + height; y++)
        {
            for (var x = left; x < left + width; x++)
            {
                var pixel = picture.GetPixel(x, y);
                if (pixel.R < 8 && pixel.G < 8 && pixel.B < 8)
                    picture.SetPixel(x, y, colour);
            }
        }
    }

    private static void Arrow(Graphics g, TilePosition tile, float down)
    {
        var (left, top, width, _) = LevelPicture.TileArea(tile, Scale);
        var (x, y) = (left + width / 2f, top + down);
        g.FillPolygon(Brushes.Yellow, new PointF[] { new(x - 6, y), new(x + 6, y), new(x, y + 10) });
    }

    // The region's number on the empty place nearest its middle, or on any of its places if none is empty.
    private static void Number(Graphics g, Level level, Region region, Font font)
    {
        var (column, row) = (region.Places.Average(place => place.Column), region.Places.Average(place => place.Row));
        var at = region.Places
            .OrderBy(place => level[place] == Tile.Empty ? 0 : 1)
            .ThenBy(place => Math.Pow(place.Column - column, 2) + Math.Pow(place.Row - row, 2))
            .First();
        var label = region.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var size = g.MeasureString(label, font);
        var (left, top, width, _) = LevelPicture.TileArea(at, Scale);
        var box = new RectangleF(left + (width - size.Width) / 2 - 1, top + 2, size.Width + 2, size.Height);
        using var brush = new SolidBrush(region.IsBox ? BoxColour : region.IsWell ? WellColour : Color.Black);
        g.FillRectangle(brush, box);
        g.DrawRectangle(Pens.White, box.Left, box.Top, box.Width, box.Height);
        g.DrawString(label, font, Brushes.White, box.Left + 1, box.Top);
    }
}
