using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WCI.Schematics;

namespace WCI.App.Services;

/// <summary>One drawing routine shared by the on-screen canvas, PNG export and the report image.</summary>
public static class SchematicDrawing
{
    private static readonly Dictionary<string, Brush> Cache = new();
    private static readonly Dictionary<HatchPattern, Brush> HatchCache = new();

    private static Brush B(string hex, double opacity = 1)
    {
        if (string.IsNullOrEmpty(hex) || hex == "none") return Brushes.Transparent;
        string key = hex + "|" + opacity.ToString("0.###", CultureInfo.InvariantCulture);
        if (Cache.TryGetValue(key, out var b)) return b;
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var br = new SolidColorBrush(c) { Opacity = opacity };
        br.Freeze();
        return Cache[key] = br;
    }

    private static Brush? GetHatchBrush(HatchPattern pat)
    {
        if (pat == HatchPattern.None) return null;
        if (HatchCache.TryGetValue(pat, out var cached)) return cached;

        var dg = new DrawingGroup();
        double tileW = 10, tileH = 10;
        switch (pat)
        {
            case HatchPattern.Cement:
                tileW = 8; tileH = 8;
                dg.Children.Add(new GeometryDrawing(null, new Pen(B("#64748B", 0.55), 1.0), new LineGeometry(new Point(0, 8), new Point(8, 0))));
                dg.Children.Add(new GeometryDrawing(B("#475569", 0.55), null, new EllipseGeometry(new Point(2.5, 2.5), 0.9, 0.9)));
                break;
            case HatchPattern.FormationSand:
                tileW = 10; tileH = 10;
                dg.Children.Add(new GeometryDrawing(B("#92400E", 0.35), null, new EllipseGeometry(new Point(2, 2), 0.9, 0.9)));
                dg.Children.Add(new GeometryDrawing(B("#92400E", 0.35), null, new EllipseGeometry(new Point(7, 6.5), 0.9, 0.9)));
                break;
            case HatchPattern.FormationCarbonate:
                tileW = 16; tileH = 10;
                dg.Children.Add(new GeometryDrawing(null, new Pen(B("#334155", 0.25), 0.8), new LineGeometry(new Point(0, 5), new Point(16, 5))));
                dg.Children.Add(new GeometryDrawing(null, new Pen(B("#334155", 0.25), 0.8), new LineGeometry(new Point(8, 0), new Point(8, 5))));
                dg.Children.Add(new GeometryDrawing(null, new Pen(B("#334155", 0.25), 0.8), new LineGeometry(new Point(0, 5), new Point(0, 10))));
                break;
            case HatchPattern.BlastJoint:
                tileW = 6; tileH = 6;
                dg.Children.Add(new GeometryDrawing(null, new Pen(B("#1E293B", 0.85), 1.3), new LineGeometry(new Point(0, 0), new Point(6, 6))));
                break;
            case HatchPattern.ScreenMesh:
                tileW = 6; tileH = 6;
                dg.Children.Add(new GeometryDrawing(null, new Pen(B("#334155", 0.55), 0.9), new LineGeometry(new Point(0, 3), new Point(6, 3))));
                dg.Children.Add(new GeometryDrawing(null, new Pen(B("#334155", 0.55), 0.9), new LineGeometry(new Point(3, 0), new Point(3, 6))));
                break;
        }
        dg.Freeze();
        var db = new DrawingBrush(dg)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, tileW, tileH),
            ViewportUnits = BrushMappingMode.Absolute
        };
        db.Freeze();
        return HatchCache[pat] = db;
    }

    public static void Draw(DrawingContext dc, SchematicModel m, ISet<string>? hidden)
    {
        dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, m.Width, m.Height));
        foreach (var s in m.Shapes)
        {
            if (hidden != null && hidden.Contains(s.Layer)) continue;
            var pen = s.Stroke == "none" || s.StrokeWidth <= 0
                ? null
                : new Pen(B(s.Stroke), s.StrokeWidth) { DashStyle = s.Dashed ? DashStyles.Dash : DashStyles.Solid };
            switch (s.Kind)
            {
                case ShapeKind.Line:
                    dc.DrawLine(pen ?? new Pen(Brushes.Black, 1), new Point(s.X1, s.Y1), new Point(s.X2, s.Y2));
                    break;
                case ShapeKind.Rect:
                    {
                        var r = new Rect(s.X1, s.Y1, Math.Abs(s.X2), Math.Abs(s.Y2));
                        dc.DrawRectangle(B(s.Fill, s.Opacity), pen, r);
                        var hb = GetHatchBrush(s.Hatch);
                        if (hb != null) dc.DrawRectangle(hb, null, r);
                        break;
                    }
                case ShapeKind.Ellipse:
                    {
                        double rx = Math.Abs(s.X2) / 2.0, ry = Math.Abs(s.Y2) / 2.0;
                        dc.DrawEllipse(B(s.Fill, s.Opacity), pen, new Point(s.X1 + rx, s.Y1 + ry), rx, ry);
                        break;
                    }
                case ShapeKind.Polygon:
                    {
                        if (s.Points.Count < 3) break;
                        var g = new StreamGeometry();
                        using (var ctx = g.Open())
                        {
                            ctx.BeginFigure(new Point(s.Points[0].X, s.Points[0].Y), true, true);
                            ctx.PolyLineTo(s.Points.Skip(1).Select(p => new Point(p.X, p.Y)).ToList(), true, false);
                        }
                        g.Freeze();
                        dc.DrawGeometry(B(s.Fill, s.Opacity), pen, g);
                        break;
                    }
                case ShapeKind.Arrow:
                    {
                        double dx = s.X2 - s.X1, dy = s.Y2 - s.Y1, len = Math.Sqrt(dx * dx + dy * dy);
                        if (len < 1) break;
                        double ux = dx / len, uy = dy / len, hx = s.X2 - ux * 10, hy = s.Y2 - uy * 10;
                        dc.DrawLine(pen ?? new Pen(B(s.Stroke), s.StrokeWidth), new Point(s.X1, s.Y1), new Point(hx, hy));
                        var ag = new StreamGeometry();
                        using (var ctx = ag.Open())
                        {
                            ctx.BeginFigure(new Point(s.X2, s.Y2), true, true);
                            ctx.LineTo(new Point(hx - uy * 5, hy + ux * 5), true, false);
                            ctx.LineTo(new Point(hx + uy * 5, hy - ux * 5), true, false);
                        }
                        ag.Freeze();
                        dc.DrawGeometry(B(s.Stroke), null, ag);
                        break;
                    }
                case ShapeKind.Text:
                    {
                        if (string.IsNullOrEmpty(s.Text)) break;
                        var ft = new FormattedText(s.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, s.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal),
                            s.FontSize, B(s.Stroke), 1.0);
                        double x = s.Anchor == "middle" ? s.X1 - ft.Width / 2 : s.Anchor == "end" ? s.X1 - ft.Width : s.X1;
                        dc.DrawText(ft, new Point(x, s.Y1 - s.FontSize * 0.85));
                        break;
                    }
            }
        }
    }

    public static byte[] ToPng(SchematicModel m, ISet<string>? hidden = null, double scale = 2)
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen()) Draw(dc, m, hidden);
        var rtb = new RenderTargetBitmap((int)(m.Width * scale), (int)(m.Height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using var ms = new MemoryStream(); enc.Save(ms); return ms.ToArray();
    }

    public static BitmapSource ToBitmap(byte[] png)
    {
        var bi = new BitmapImage(); using var ms = new MemoryStream(png);
        bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.StreamSource = ms; bi.EndInit(); bi.Freeze(); return bi;
    }
}
