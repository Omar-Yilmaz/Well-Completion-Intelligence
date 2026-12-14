using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WCI.App.Services;
using WCI.Schematics;

namespace WCI.App.Views;

public sealed class SchematicCanvas : FrameworkElement
{
    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(nameof(Model), typeof(SchematicModel), typeof(SchematicCanvas),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));
    public static readonly DependencyProperty VersionProperty = DependencyProperty.Register(nameof(Version), typeof(int), typeof(SchematicCanvas),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty HiddenProperty = DependencyProperty.Register(nameof(Hidden), typeof(ISet<string>), typeof(SchematicCanvas),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ShowCrosshairProperty = DependencyProperty.Register(nameof(ShowCrosshair), typeof(bool), typeof(SchematicCanvas),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty HoveredDepthTextProperty = DependencyProperty.Register(nameof(HoveredDepthText), typeof(string), typeof(SchematicCanvas),
        new FrameworkPropertyMetadata("Move cursor over wellbore for depth readout"));
    public static readonly DependencyProperty InspectedComponentTextProperty = DependencyProperty.Register(nameof(InspectedComponentText), typeof(string), typeof(SchematicCanvas),
        new FrameworkPropertyMetadata("Click any component on the schematic to inspect its specs."));

    public SchematicModel? Model { get => (SchematicModel?)GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
    /// <summary>Bump to force a redraw after layer toggles.</summary>
    public int Version { get => (int)GetValue(VersionProperty); set => SetValue(VersionProperty, value); }
    public ISet<string>? Hidden { get => (ISet<string>?)GetValue(HiddenProperty); set => SetValue(HiddenProperty, value); }
    public bool ShowCrosshair { get => (bool)GetValue(ShowCrosshairProperty); set => SetValue(ShowCrosshairProperty, value); }
    public string HoveredDepthText { get => (string)GetValue(HoveredDepthTextProperty); set => SetValue(HoveredDepthTextProperty, value); }
    public string InspectedComponentText { get => (string)GetValue(InspectedComponentTextProperty); set => SetValue(InspectedComponentTextProperty, value); }

    private Point? _cursorPos;
    private static readonly Brush CrosshairBg = new SolidColorBrush(Color.FromRgb(15, 23, 42));
    private static readonly Brush CrosshairAccent = new SolidColorBrush(Color.FromRgb(2, 132, 199));
    private static readonly Pen CrosshairPen = new(CrosshairAccent, 1.2) { DashStyle = DashStyles.Dash };

    protected override Size MeasureOverride(Size a) => Model == null ? new Size(0, 0) : new Size(Model.Width, Model.Height);

    protected override void OnRender(DrawingContext dc)
    {
        if (Model == null) return;
        SchematicDrawing.Draw(dc, Model, Hidden);

        // Optional live depth-crosshair laser line & depth readout pill
        if (ShowCrosshair && _cursorPos is Point p && Model.YToDepthFt(p.Y) is double depthFt)
        {
            dc.DrawLine(CrosshairPen, new Point(24, p.Y), new Point(Model.Width - 24, p.Y));
            string label = Model.Conceptual
                ? $"Schematic Y = {p.Y:0} px (conceptual)"
                : $"{depthFt:0} ft MD  ({depthFt * 0.3048:0.#} m)";
            var ft = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                11, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double bx = 28, by = Math.Max(Model.TopY, p.Y - ft.Height - 8);
            dc.DrawRoundedRectangle(CrosshairBg, new Pen(CrosshairAccent, 1), new Rect(bx, by, ft.Width + 14, ft.Height + 6), 4, 4);
            dc.DrawText(ft, new Point(bx + 7, by + 3));
        }
    }

    private Shape? HitTestShape(Point p)
    {
        if (Model == null) return null;
        foreach (var s in Model.Shapes.AsEnumerable().Reverse())
        {
            if (string.IsNullOrEmpty(s.Tooltip) || (Hidden?.Contains(s.Layer) ?? false) || s.Kind == ShapeKind.Text) continue;
            bool hit = s.Kind switch
            {
                ShapeKind.Rect or ShapeKind.Ellipse => new Rect(s.X1, s.Y1, Math.Abs(s.X2), Math.Abs(s.Y2)).Contains(p),
                ShapeKind.Polygon => s.Points.Count > 0 && new Rect(s.Points.Min(q => q.X), s.Points.Min(q => q.Y), s.Points.Max(q => q.X) - s.Points.Min(q => q.X), s.Points.Max(q => q.Y) - s.Points.Min(q => q.Y)).Contains(p),
                _ => new Rect(Math.Min(s.X1, s.X2) - 5, Math.Min(s.Y1, s.Y2) - 5, Math.Abs(s.X2 - s.X1) + 10, Math.Abs(s.Y2 - s.Y1) + 10).Contains(p)
            };
            if (hit) return s;
        }
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Model == null) return;
        var p = e.GetPosition(this);
        _cursorPos = p;

        var hit = HitTestShape(p);
        string? tip = hit?.Tooltip;
        if (!Equals(ToolTip, tip)) ToolTip = tip;

        if (ShowCrosshair)
        {
            HoveredDepthText = Model.YToDepthFt(p.Y) is double d
                ? (Model.Conceptual ? $"Conceptual position • Y={p.Y:0} px" : $"Cursor depth: {d:0} ft MD ({d * 0.3048:0.#} m)")
                : "Cursor outside wellbore span";
            InvalidateVisual();
        }
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (Model == null) return;
        var hit = HitTestShape(e.GetPosition(this));
        if (hit != null)
            InspectedComponentText = $"[{hit.Layer}] {hit.Tooltip}";
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _cursorPos = null;
        if (ShowCrosshair) InvalidateVisual();
    }
}
