using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using C64Bot.LodeRunner;
using Msagl = Microsoft.Msagl.Core;
using Region = C64Bot.LodeRunner.Region;

namespace C64Bot.Tools;

// A picture of a level's map: each region a circle with its number and gold, falls between them as yellow arrows, pits
// as cyan arrows with their letters, and beside it the list of pits. MSAGL lays it out in layers and routes the arrows;
// this draws what it gives.
internal static class MapPicture
{
    private const float Radius = 22;
    private const int ListWidth = 700;

    public static void Save(LevelMap map, int number, string path)
    {
        var regions = map.Regions;
        var graph = new Msagl.Layout.GeometryGraph();
        var nodes = new Dictionary<Region, Msagl.Layout.Node>();
        foreach (var region in regions.All)
        {
            var circle = Msagl.Geometry.Curves.CurveFactory.CreateCircle(Radius, new Msagl.Geometry.Point(0, 0));
            nodes[region] = new Msagl.Layout.Node(circle, region);
            graph.Nodes.Add(nodes[region]);
        }

        using var measure = Graphics.FromImage(new Bitmap(1, 1));
        using var labelFont = new Font("Arial", 12, FontStyle.Bold, GraphicsUnit.Pixel);
        var arrows = new List<(Msagl.Layout.Edge Edge, Color Colour, string? Label)>();
        foreach (var fall in regions.Falls.DistinctBy(fall => (fall.From, fall.To)))
            arrows.Add((Arrow(fall.From, fall.To, null), Color.Yellow, null));

        var legs = map.Pits
            .SelectMany((pit, i) => Legs(pit).Select(leg => (leg.From, leg.To, Letter: RegionPicture.Letter(i))))
            .GroupBy(leg => (leg.From, leg.To));
        foreach (var group in legs)
        {
            var label = string.Join(",", group.Select(leg => leg.Letter).Distinct());
            arrows.Add((Arrow(group.Key.From, group.Key.To, label), Color.Cyan, label));
        }

        var settings = new Microsoft.Msagl.Layout.Layered.SugiyamaLayoutSettings { NodeSeparation = 40, LayerSeparation = 60 };
        Microsoft.Msagl.Miscellaneous.LayoutHelpers.CalculateLayout(graph, settings, null);

        // From the layout, where y grows upwards, to the picture.
        const float Margin = 30;
        var box = graph.BoundingBox;
        var graphWidth = (int)(box.Width + 2 * Margin);
        var graphHeight = (int)(box.Height + 2 * Margin);
        PointF On(Msagl.Geometry.Point point) => new((float)(point.X - box.Left) + Margin, (float)(box.Top - point.Y) + Margin);

        var height = Math.Max(graphHeight + 80, 80 + (map.Pits.Count + 3) * 17);
        using var picture = new Bitmap(graphWidth + 30 + ListWidth, height, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(picture);
        g.Clear(Color.Black);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        foreach (var (edge, colour, label) in arrows)
        {
            var curve = edge.Curve;
            var points = Enumerable.Range(0, 41)
                .Select(i => On(curve[curve.ParStart + (curve.ParEnd - curve.ParStart) * i / 40]))
                .ToList();
            if (edge.EdgeGeometry.TargetArrowhead is { } head)
                points.Add(On(head.TipPosition));

            using var pen = new Pen(colour, 2) { CustomEndCap = new AdjustableArrowCap(5, 5) };
            g.DrawLines(pen, [.. points]);
            if (label is not null && edge.Label is { } placed)
            {
                var centre = On(placed.Center);
                var size = g.MeasureString(label, labelFont);
                g.FillRectangle(Brushes.Black, centre.X - size.Width / 2, centre.Y - size.Height / 2, size.Width, size.Height);
                g.DrawString(label, labelFont, Brushes.Cyan, centre.X - size.Width / 2, centre.Y - size.Height / 2);
            }
        }

        using var numberFont = new Font("Arial", 15, FontStyle.Bold, GraphicsUnit.Pixel);
        using var smallFont = new Font("Arial", 11, FontStyle.Regular, GraphicsUnit.Pixel);
        foreach (var (region, node) in nodes)
        {
            var at = On(node.Center);
            using var brush = new SolidBrush(region.IsBox ? Color.FromArgb(0x80, 0x20, 0x20)
                : region.IsWell ? Color.FromArgb(0x20, 0x40, 0x90) : Color.FromArgb(0x40, 0x40, 0x40));
            g.FillEllipse(brush, at.X - Radius, at.Y - Radius, 2 * Radius, 2 * Radius);
            if (map.LeadsOut(region))
            {
                using var outPen = new Pen(Color.LimeGreen, 3);
                g.DrawEllipse(outPen, at.X - Radius - 4, at.Y - Radius - 4, 2 * Radius + 8, 2 * Radius + 8);
            }

            using var border = new Pen(region == regions.Start ? Color.White : Color.Gray, region == regions.Start ? 3 : 1);
            g.DrawEllipse(border, at.X - Radius, at.Y - Radius, 2 * Radius, 2 * Radius);
            Centred(g, region.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), numberFont, at.X, at.Y - 13);
            if (map.GoldIn(region).Count > 0)
                Centred(g, $"{map.GoldIn(region).Count} gold", smallFont, at.X, at.Y + 3);
        }

        using var legend = new Font("Arial", 13, FontStyle.Regular, GraphicsUnit.Pixel);
        g.DrawString(
            $"Level {number}'s map, laid out by MSAGL. Thick white ring: where he starts; green ring: leads out at the end.",
            legend, Brushes.White, 8, graphHeight + 8);
        g.DrawString(
            "Red: a box; blue: a well. Yellow arrows: falls. Cyan arrows: pits, with their letters as in the list.",
            legend, Brushes.White, 8, graphHeight + 26);

        using var listFont = new Font("Consolas", 12, FontStyle.Regular, GraphicsUnit.Pixel);
        var x = graphWidth + 30f;
        g.DrawString("Pits from region to region (> through another), holes in the order dug:", legend, Brushes.White, x, 12);
        var y = 36f;
        for (var i = 0; i < map.Pits.Count; i++)
        {
            var pit = map.Pits[i];
            var way = string.Join(" > ", Legs(pit).Select(leg => leg.From.Number).Append(pit.To.Number));
            var digs = string.Join(" ", pit.Digs.Select(dig => Name(dig.Hole)));
            var gold = pit.Gold.Count > 0 ? $"  gold {string.Join(" ", pit.Gold.Select(Name))}" : "";
            g.DrawString($"{RegionPicture.Letter(i),-3}{way,-16}{pit.Digs.Count,2} holes  {digs}{gold}", listFont, Brushes.White, x, y);
            y += 17;
        }

        if (map.OutOfReach.Count > 0)
        {
            g.DrawString(
                $"Gold out of reach without the guards: {string.Join(" ", map.OutOfReach.Select(Name))}",
                listFont, Brushes.Orange, x, y + 8);
        }

        picture.Save(path, ImageFormat.Png);

        // An arrow for the layout, with room for its label if it has one.
        Msagl.Layout.Edge Arrow(Region from, Region to, string? label)
        {
            var edge = new Msagl.Layout.Edge(nodes[from], nodes[to]);
            edge.EdgeGeometry.TargetArrowhead = new Msagl.Layout.Arrowhead();
            if (label is not null)
            {
                var size = measure.MeasureString(label, labelFont);
                edge.Label = new Msagl.Layout.Label(size.Width + 4, size.Height, edge);
            }

            graph.Edges.Add(edge);
            return edge;
        }
    }

    // The pit's way, region by region.
    private static IEnumerable<(Region From, Region To)> Legs(Pit pit)
    {
        var stops = new List<Region> { pit.From };
        stops.AddRange(pit.Through);
        stops.Add(pit.To);
        for (var i = 0; i + 1 < stops.Count; i++)
            yield return (stops[i], stops[i + 1]);
    }

    private static void Centred(Graphics g, string text, Font font, float x, float y)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, Brushes.White, x - size.Width / 2, y);
    }

    private static string Name(TilePosition tile) => $"{(char)('A' + tile.Row)}{tile.Column}";
}
