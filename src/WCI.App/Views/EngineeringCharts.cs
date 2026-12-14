using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WCI.App.Views;

public sealed record SkinSweepPoint(double St, double Q, double FE);

public static class ChartExporter
{
    /// <summary>Renders any WPF chart control to a crisp 2x DPI PNG byte array for lab reports or slides.</summary>
    public static byte[] RenderToPng(FrameworkElement el, double scale = 2.0)
    {
        double w = Math.Max(640, el.ActualWidth);
        double h = Math.Max(280, el.ActualHeight);
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(w * scale), (int)Math.Ceiling(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        rtb.Render(el);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }
}

/// <summary>
/// Native vector dual-axis engineering chart plotting Production Rate Q (STB/D) and Flow Efficiency FE
/// versus Total Skin St, with shaded Stimulated/Moderate/Damaged regime bands, operating-point halo, and hover crosshair.
/// </summary>
public sealed class SkinSensitivityChart : FrameworkElement
{
    public static readonly DependencyProperty SweepDataProperty = DependencyProperty.Register(
        nameof(SweepData), typeof(IReadOnlyList<SkinSweepPoint>), typeof(SkinSensitivityChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty CurrentStProperty = DependencyProperty.Register(
        nameof(CurrentSt), typeof(double), typeof(SkinSensitivityChart),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty CurrentQProperty = DependencyProperty.Register(
        nameof(CurrentQ), typeof(double), typeof(SkinSensitivityChart),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty CurrentFEProperty = DependencyProperty.Register(
        nameof(CurrentFE), typeof(double), typeof(SkinSensitivityChart),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty IdealQProperty = DependencyProperty.Register(
        nameof(IdealQ), typeof(double), typeof(SkinSensitivityChart),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<SkinSweepPoint>? SweepData { get => (IReadOnlyList<SkinSweepPoint>?)GetValue(SweepDataProperty); set => SetValue(SweepDataProperty, value); }
    public double CurrentSt { get => (double)GetValue(CurrentStProperty); set => SetValue(CurrentStProperty, value); }
    public double CurrentQ { get => (double)GetValue(CurrentQProperty); set => SetValue(CurrentQProperty, value); }
    public double CurrentFE { get => (double)GetValue(CurrentFEProperty); set => SetValue(CurrentFEProperty, value); }
    public double IdealQ { get => (double)GetValue(IdealQProperty); set => SetValue(IdealQProperty, value); }

    private Point? _hoverPos;

    public SkinSensitivityChart()
    {
        MinHeight = 270;
        ClipToBounds = true;
        Cursor = Cursors.Cross;
        Loaded += (_, _) => ThemeService.ThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => ThemeService.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(bool _) => InvalidateVisual();
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); _hoverPos = e.GetPosition(this); InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); _hoverPos = null; InvalidateVisual(); }

    private Brush Res(string key, Color fallback) => TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    private FormattedText Txt(string text, double size, Brush brush, FontWeight? weight = null) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, weight ?? FontWeights.Normal, FontStretches.Normal),
            size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 160 || h < 140) return;

        var bg = Res("ChartBgBrush", Color.FromRgb(9, 17, 33));
        var grid = Res("ChartGridBrush", Color.FromRgb(27, 42, 71));
        var border = Res("BorderBrushX", Color.FromRgb(36, 53, 84));
        var accent = Res("AccentBrush", Color.FromRgb(56, 189, 248));
        var good = Res("GoodBrush", Color.FromRgb(52, 211, 153));
        var warn = Res("WarnBrush", Color.FromRgb(251, 191, 36));
        var bad = Res("BadBrush", Color.FromRgb(248, 113, 113));
        var text = Res("TextBrush", Color.FromRgb(241, 245, 249));
        var muted = Res("MutedBrush", Color.FromRgb(148, 163, 184));
        var panel = Res("PanelBrush", Color.FromRgb(13, 21, 38));

        dc.DrawRoundedRectangle(bg, new Pen(border, 1), new Rect(0.5, 0.5, w - 1, h - 1), 10, 10);

        var pts = SweepData;
        if (pts == null || pts.Count < 2)
        {
            var empty = Txt("Press Calculate to plot Q & Flow Efficiency vs. Total Skin (St)", 12.5, muted);
            dc.DrawText(empty, new Point((w - empty.Width) / 2, (h - empty.Height) / 2));
            return;
        }

        double left = 66, right = w - 60, top = 36, bottom = h - 40;
        double pw = Math.Max(10, right - left), ph = Math.Max(10, bottom - top);

        double minSt = pts[0].St, maxSt = pts[^1].St;
        double maxQ = Math.Max(pts.Max(p => p.Q), IdealQ) * 1.12;
        if (maxQ <= 0) maxQ = 100;
        double maxFe = Math.Max(1.2, pts.Max(p => p.FE) * 1.1);

        double X(double st) => left + (st - minSt) / Math.Max(1e-6, maxSt - minSt) * pw;
        double Yq(double q) => bottom - Math.Clamp(q / maxQ, 0, 1.05) * ph;
        double Yfe(double fe) => bottom - Math.Clamp(fe / maxFe, 0, 1.05) * ph;

        // Subtle shaded engineering regime zones (Stimulated <0 | Moderate 0..5 | Damaged >5)
        double x0 = Math.Clamp(X(0), left, right);
        double x5 = Math.Clamp(X(5), left, right);
        if (x0 > left)
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(20, 52, 211, 153)), null, new Rect(left, top, x0 - left, ph));
        if (x5 > x0)
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(14, 251, 191, 36)), null, new Rect(x0, top, x5 - x0, ph));
        if (right > x5)
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(18, 248, 113, 113)), null, new Rect(x5, top, right - x5, ph));

        // Header & Legend
        dc.DrawText(Txt("Skin Sensitivity Curve — Rate Q & Flow Efficiency FE vs. Total Skin St", 12, text, FontWeights.SemiBold), new Point(14, 10));
        var legFe = Txt("● FE", 11, good, FontWeights.SemiBold);
        var legQ = Txt("● Q (STB/D)", 11, accent, FontWeights.SemiBold);
        dc.DrawText(legFe, new Point(right - legFe.Width, 11));
        dc.DrawText(legQ, new Point(right - legFe.Width - legQ.Width - 14, 11));

        // Gridlines & Axis Ticks
        var gridPen = new Pen(grid, 1);
        for (int i = 0; i <= 4; i++)
        {
            double frac = i / 4.0;
            double y = bottom - frac * ph;
            dc.DrawLine(gridPen, new Point(left, y), new Point(right, y));
            var qLbl = Txt($"{maxQ * frac:0}", 10.5, accent);
            dc.DrawText(qLbl, new Point(left - qLbl.Width - 8, y - qLbl.Height / 2));
            var feLbl = Txt($"{maxFe * frac:0.00}", 10.5, good);
            dc.DrawText(feLbl, new Point(right + 8, y - feLbl.Height / 2));
        }

        for (double s = Math.Ceiling(minSt / 5.0) * 5.0; s <= maxSt; s += 5.0)
        {
            double x = X(s);
            dc.DrawLine(gridPen, new Point(x, top), new Point(x, bottom));
            var xLbl = Txt($"{s:0}", 10.5, muted);
            dc.DrawText(xLbl, new Point(x - xLbl.Width / 2, bottom + 6));
        }
        var xTitle = Txt("Total Skin St   (Stimulated < 0  |  Moderate 0–5  |  Damaged > 5)", 10.5, muted);
        dc.DrawText(xTitle, new Point(left + (pw - xTitle.Width) / 2, h - 18));

        // Zero-skin line & regime labels
        if (minSt < 0 && maxSt > 0)
        {
            dc.DrawLine(new Pen(good, 1.1) { DashStyle = DashStyles.Dash }, new Point(x0, top), new Point(x0, bottom));
            dc.DrawText(Txt("Stimulated", 9.5, good), new Point(left + 5, top + 3));
            dc.DrawText(Txt("Damaged Zone", 9.5, bad), new Point(Math.Min(right - 72, x5 + 6), top + 3));
        }

        // Ideal Q dashed horizontal reference line
        if (IdealQ > 0)
        {
            double yIdeal = Yq(IdealQ);
            dc.DrawLine(new Pen(warn, 1.2) { DashStyle = DashStyles.Dash }, new Point(left, yIdeal), new Point(right, yIdeal));
            var idealTxt = Txt($"Q_ideal = {IdealQ:0.#} STB/D", 10, warn, FontWeights.SemiBold);
            dc.DrawText(idealTxt, new Point(right - idealTxt.Width - 6, Math.Max(top + 16, yIdeal - idealTxt.Height - 2)));
        }

        // Gradient Area Fill under Q
        var areaGeo = new StreamGeometry();
        using (var ctx = areaGeo.Open())
        {
            ctx.BeginFigure(new Point(X(pts[0].St), bottom), true, true);
            foreach (var p in pts) ctx.LineTo(new Point(X(p.St), Yq(p.Q)), false, false);
            ctx.LineTo(new Point(X(pts[^1].St), bottom), false, false);
        }
        areaGeo.Freeze();
        var ac = (accent as SolidColorBrush)?.Color ?? Color.FromRgb(56, 189, 248);
        dc.DrawGeometry(new LinearGradientBrush(Color.FromArgb(62, ac.R, ac.G, ac.B), Color.FromArgb(4, ac.R, ac.G, ac.B), 90), null, areaGeo);

        // Q & FE Curves
        var qGeo = new StreamGeometry();
        using (var ctx = qGeo.Open())
        {
            ctx.BeginFigure(new Point(X(pts[0].St), Yq(pts[0].Q)), false, false);
            for (int i = 1; i < pts.Count; i++) ctx.LineTo(new Point(X(pts[i].St), Yq(pts[i].Q)), true, true);
        }
        qGeo.Freeze();
        dc.DrawGeometry(null, new Pen(accent, 2.6) { LineJoin = PenLineJoin.Round }, qGeo);

        var feGeo = new StreamGeometry();
        using (var ctx = feGeo.Open())
        {
            ctx.BeginFigure(new Point(X(pts[0].St), Yfe(pts[0].FE)), false, false);
            for (int i = 1; i < pts.Count; i++) ctx.LineTo(new Point(X(pts[i].St), Yfe(pts[i].FE)), true, true);
        }
        feGeo.Freeze();
        dc.DrawGeometry(null, new Pen(good, 2.0) { LineJoin = PenLineJoin.Round }, feGeo);

        // Operating Point Marker with double luminous halo
        if (CurrentSt >= minSt && CurrentSt <= maxSt && CurrentQ > 0)
        {
            double ox = X(CurrentSt), oy = Yq(CurrentQ);
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(40, 251, 191, 36)), null, new Point(ox, oy), 15, 15);
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(80, 251, 191, 36)), null, new Point(ox, oy), 9, 9);
            dc.DrawEllipse(warn, new Pen(panel, 2), new Point(ox, oy), 5.5, 5.5);

            var badgeTxt = Txt($"Active: St={CurrentSt:0.##} | Q={CurrentQ:0.#} | FE={CurrentFE:0.##}", 10.5, text, FontWeights.SemiBold);
            double bx = ox + 14;
            if (bx + badgeTxt.Width + 14 > right) bx = ox - badgeTxt.Width - 26;
            double by = Math.Clamp(oy - 14, top + 18, bottom - badgeTxt.Height - 10);
            dc.DrawRoundedRectangle(panel, new Pen(warn, 1.2), new Rect(bx, by, badgeTxt.Width + 12, badgeTxt.Height + 6), 5, 5);
            dc.DrawText(badgeTxt, new Point(bx + 6, by + 3));
        }

        // Hover Crosshair
        if (_hoverPos is Point hp && hp.X >= left && hp.X <= right && hp.Y >= top && hp.Y <= bottom)
        {
            double stHover = minSt + (hp.X - left) / pw * (maxSt - minSt);
            var nearest = pts.OrderBy(p => Math.Abs(p.St - stHover)).First();
            double hx = X(nearest.St);

            dc.DrawLine(new Pen(accent, 1.1) { DashStyle = DashStyles.Dot }, new Point(hx, top), new Point(hx, bottom));
            dc.DrawEllipse(accent, new Pen(panel, 1.5), new Point(hx, Yq(nearest.Q)), 4.5, 4.5);
            dc.DrawEllipse(good, new Pen(panel, 1.5), new Point(hx, Yfe(nearest.FE)), 4.5, 4.5);

            var tip = Txt($"St = {nearest.St:0.#}   Q = {nearest.Q:0.#} STB/D   FE = {nearest.FE:0.###}", 10.5, text, FontWeights.SemiBold);
            double tx = Math.Clamp(hx - tip.Width / 2 - 6, left + 4, right - tip.Width - 16);
            dc.DrawRoundedRectangle(panel, new Pen(accent, 1.2), new Rect(tx, top + 4, tip.Width + 12, tip.Height + 6), 5, 5);
            dc.DrawText(tip, new Point(tx + 6, top + 7));
        }
    }
}

/// <summary>
/// Near-Wellbore Darcy Radial Pressure Funnel p(r) from wellbore radius rw to drainage radius re,
/// comparing Ideal Undamaged flow against Actual Damaged flow and highlighting the ΔP_skin pressure loss zone.
/// </summary>
public sealed class RadialPressureProfileChart : FrameworkElement
{
    public static readonly DependencyProperty RwProperty = DependencyProperty.Register(nameof(Rw), typeof(double), typeof(RadialPressureProfileChart), new FrameworkPropertyMetadata(0.375, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ReProperty = DependencyProperty.Register(nameof(Re), typeof(double), typeof(RadialPressureProfileChart), new FrameworkPropertyMetadata(660.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty RsProperty = DependencyProperty.Register(nameof(Rs), typeof(double), typeof(RadialPressureProfileChart), new FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty DeltaPProperty = DependencyProperty.Register(nameof(DeltaP), typeof(double), typeof(RadialPressureProfileChart), new FrameworkPropertyMetadata(1000.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty DeltaPSkinProperty = DependencyProperty.Register(nameof(DeltaPSkin), typeof(double), typeof(RadialPressureProfileChart), new FrameworkPropertyMetadata(540.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ReservoirPProperty = DependencyProperty.Register(nameof(ReservoirP), typeof(double), typeof(RadialPressureProfileChart), new FrameworkPropertyMetadata(2500.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty HasResultProperty = DependencyProperty.Register(nameof(HasResult), typeof(bool), typeof(RadialPressureProfileChart), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Rw { get => (double)GetValue(RwProperty); set => SetValue(RwProperty, value); }
    public double Re { get => (double)GetValue(ReProperty); set => SetValue(ReProperty, value); }
    public double Rs { get => (double)GetValue(RsProperty); set => SetValue(RsProperty, value); }
    public double DeltaP { get => (double)GetValue(DeltaPProperty); set => SetValue(DeltaPProperty, value); }
    public double DeltaPSkin { get => (double)GetValue(DeltaPSkinProperty); set => SetValue(DeltaPSkinProperty, value); }
    public double ReservoirP { get => (double)GetValue(ReservoirPProperty); set => SetValue(ReservoirPProperty, value); }
    public bool HasResult { get => (bool)GetValue(HasResultProperty); set => SetValue(HasResultProperty, value); }

    private Point? _hoverPos;

    public RadialPressureProfileChart()
    {
        MinHeight = 270;
        ClipToBounds = true;
        Cursor = Cursors.Cross;
        Loaded += (_, _) => ThemeService.ThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => ThemeService.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(bool _) => InvalidateVisual();
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); _hoverPos = e.GetPosition(this); InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); _hoverPos = null; InvalidateVisual(); }

    private Brush Res(string key, Color fallback) => TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    private FormattedText Txt(string text, double size, Brush brush, FontWeight? weight = null) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, weight ?? FontWeights.Normal, FontStretches.Normal),
            size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 160 || h < 140) return;

        var bg = Res("ChartBgBrush", Color.FromRgb(9, 17, 33));
        var grid = Res("ChartGridBrush", Color.FromRgb(27, 42, 71));
        var border = Res("BorderBrushX", Color.FromRgb(36, 53, 84));
        var accent = Res("AccentBrush", Color.FromRgb(56, 189, 248));
        var good = Res("GoodBrush", Color.FromRgb(52, 211, 153));
        var bad = Res("BadBrush", Color.FromRgb(248, 113, 113));
        var text = Res("TextBrush", Color.FromRgb(241, 245, 249));
        var muted = Res("MutedBrush", Color.FromRgb(148, 163, 184));
        var panel = Res("PanelBrush", Color.FromRgb(13, 21, 38));

        dc.DrawRoundedRectangle(bg, new Pen(border, 1), new Rect(0.5, 0.5, w - 1, h - 1), 10, 10);

        if (!HasResult || Re <= Rw || DeltaP <= 0)
        {
            var empty = Txt("Press Calculate to plot Near-Wellbore Radial Pressure Funnel p(r)", 12.5, muted);
            dc.DrawText(empty, new Point((w - empty.Width) / 2, (h - empty.Height) / 2));
            return;
        }

        double left = 68, right = w - 28, top = 36, bottom = h - 40;
        double pw = Math.Max(10, right - left), ph = Math.Max(10, bottom - top);

        double pe = Math.Max(DeltaP + 400, ReservoirP);
        double pwf = pe - DeltaP;
        double dpEff = Math.Max(1, DeltaP - DeltaPSkin);
        double rw = Math.Max(0.1, Rw), re = Math.Max(rw + 10, Re);
        double rs = Math.Clamp(Rs > rw ? Rs : rw * 8.0, rw * 1.5, re * 0.25);

        double lnMin = Math.Log(rw), lnMax = Math.Log(re);
        double pMin = Math.Min(pwf, pe - DeltaP) - DeltaP * 0.12;
        double pMax = pe + DeltaP * 0.10;

        double Xr(double r) => left + (Math.Log(Math.Clamp(r, rw, re)) - lnMin) / (lnMax - lnMin) * pw;
        double Yp(double p) => bottom - Math.Clamp((p - pMin) / Math.Max(1, pMax - pMin), 0, 1) * ph;

        // Pressure formulas (log-linear in outer reservoir, sharp near-wellbore skin drop inside rw..rs)
        double PIdeal(double r) => pe - dpEff * (Math.Log(re / r) / Math.Log(re / rw));
        double PActual(double r)
        {
            double pOuter = PIdeal(r);
            if (r >= rs) return pOuter;
            double frac = Math.Log(rs / r) / Math.Log(rs / rw); // 0 at rs, 1 at rw
            return pOuter - DeltaPSkin * frac;
        }

        // Shaded damaged zone (rw to rs)
        double xRs = Xr(rs);
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(24, 248, 113, 113)), null, new Rect(left, top, Math.Max(4, xRs - left), ph));
        dc.DrawLine(new Pen(bad, 1) { DashStyle = DashStyles.Dash }, new Point(xRs, top), new Point(xRs, bottom));
        dc.DrawText(Txt($"Skin Zone (r_s ≈ {rs:0.#} ft)", 9.5, bad, FontWeights.SemiBold), new Point(xRs + 5, top + 3));

        // Title & legend
        dc.DrawText(Txt("Radial Pressure Funnel p(r) — Log-Radius Near-Wellbore Skin Loss", 12, text, FontWeights.SemiBold), new Point(14, 10));
        var legAct = Txt("● Actual p(r)", 11, accent, FontWeights.SemiBold);
        var legId = Txt("-- Ideal (S=0)", 11, good, FontWeights.SemiBold);
        dc.DrawText(legAct, new Point(right - legAct.Width, 11));
        dc.DrawText(legId, new Point(right - legAct.Width - legId.Width - 14, 11));

        // Gridlines
        var gridPen = new Pen(grid, 1);
        for (int i = 0; i <= 4; i++)
        {
            double f = i / 4.0;
            double pVal = pMin + f * (pMax - pMin);
            double y = bottom - f * ph;
            dc.DrawLine(gridPen, new Point(left, y), new Point(right, y));
            var lbl = Txt($"{pVal:0} psi", 10, muted);
            dc.DrawText(lbl, new Point(left - lbl.Width - 7, y - lbl.Height / 2));
        }

        double[] rTicks = { rw, rs, 10, 50, 200, re };
        foreach (double rt in rTicks.Where(v => v >= rw && v <= re))
        {
            double x = Xr(rt);
            dc.DrawLine(gridPen, new Point(x, top), new Point(x, bottom));
            var lbl = Txt(rt < 2 ? $"{rt:0.##}" : $"{rt:0}", 10, muted);
            dc.DrawText(lbl, new Point(x - lbl.Width / 2, bottom + 6));
        }
        var xTitle = Txt("Radial Distance r from Wellbore Center (ft, log scale)   r_w → r_s → r_e", 10.5, muted);
        dc.DrawText(xTitle, new Point(left + (pw - xTitle.Width) / 2, h - 18));

        // Build Ideal & Actual curves + shaded ΔP_skin loss wedge
        int steps = 80;
        var idealPts = new Point[steps + 1];
        var actualPts = new Point[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double r = Math.Exp(lnMin + (i / (double)steps) * (lnMax - lnMin));
            idealPts[i] = new Point(Xr(r), Yp(PIdeal(r)));
            actualPts[i] = new Point(Xr(r), Yp(PActual(r)));
        }

        var lossGeo = new StreamGeometry();
        using (var ctx = lossGeo.Open())
        {
            ctx.BeginFigure(idealPts[0], true, true);
            for (int i = 1; i <= steps; i++) ctx.LineTo(idealPts[i], false, false);
            for (int i = steps; i >= 0; i--) ctx.LineTo(actualPts[i], false, false);
        }
        lossGeo.Freeze();
        dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(44, 248, 113, 113)), null, lossGeo);

        var idGeo = new StreamGeometry();
        using (var ctx = idGeo.Open())
        {
            ctx.BeginFigure(idealPts[0], false, false);
            for (int i = 1; i <= steps; i++) ctx.LineTo(idealPts[i], true, true);
        }
        idGeo.Freeze();
        dc.DrawGeometry(null, new Pen(good, 2.0) { DashStyle = DashStyles.Dash }, idGeo);

        var actGeo = new StreamGeometry();
        using (var ctx = actGeo.Open())
        {
            ctx.BeginFigure(actualPts[0], false, false);
            for (int i = 1; i <= steps; i++) ctx.LineTo(actualPts[i], true, true);
        }
        actGeo.Freeze();
        dc.DrawGeometry(null, new Pen(accent, 2.6), actGeo);

        // ΔP_skin annotation arrow at r_w
        double yIdRw = Yp(PIdeal(rw)), yActRw = Yp(PActual(rw));
        if (Math.Abs(yActRw - yIdRw) > 12)
        {
            dc.DrawLine(new Pen(bad, 2.2), new Point(left + 6, yIdRw), new Point(left + 6, yActRw));
            var dpLbl = Txt($"ΔP_skin = {DeltaPSkin:0.#} psi", 10.5, text, FontWeights.SemiBold);
            double by = (yIdRw + yActRw) / 2 - dpLbl.Height / 2;
            dc.DrawRoundedRectangle(panel, new Pen(bad, 1.2), new Rect(left + 14, by - 3, dpLbl.Width + 12, dpLbl.Height + 6), 5, 5);
            dc.DrawText(dpLbl, new Point(left + 20, by));
        }

        // Hover crosshair
        if (_hoverPos is Point hp && hp.X >= left && hp.X <= right && hp.Y >= top && hp.Y <= bottom)
        {
            double frac = (hp.X - left) / pw;
            double rHover = Math.Exp(lnMin + frac * (lnMax - lnMin));
            double pId = PIdeal(rHover), pAct = PActual(rHover);
            dc.DrawLine(new Pen(accent, 1.1) { DashStyle = DashStyles.Dot }, new Point(hp.X, top), new Point(hp.X, bottom));
            dc.DrawEllipse(good, new Pen(panel, 1.5), new Point(hp.X, Yp(pId)), 4.2, 4.2);
            dc.DrawEllipse(accent, new Pen(panel, 1.5), new Point(hp.X, Yp(pAct)), 4.2, 4.2);

            var tip = Txt($"r = {rHover:0.##} ft   |   Ideal: {pId:0.#} psi   |   Actual: {pAct:0.#} psi", 10.5, text, FontWeights.SemiBold);
            double tx = Math.Clamp(hp.X - tip.Width / 2 - 6, left + 4, right - tip.Width - 16);
            dc.DrawRoundedRectangle(panel, new Pen(accent, 1.2), new Rect(tx, top + 4, tip.Width + 12, tip.Height + 6), 5, 5);
            dc.DrawText(tip, new Point(tx + 6, top + 7));
        }
    }
}

/// <summary>
/// Darcy Inflow Performance Relationship (IPR: p_wf vs Q) comparing Ideal (St=0), Actual, and Acidized/Stimulated (Sfm=-2) curves.
/// </summary>
public sealed class IprDrawdownChart : FrameworkElement
{
    public static readonly DependencyProperty ReservoirPProperty = DependencyProperty.Register(nameof(ReservoirP), typeof(double), typeof(IprDrawdownChart), new FrameworkPropertyMetadata(2500.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty DeltaPProperty = DependencyProperty.Register(nameof(DeltaP), typeof(double), typeof(IprDrawdownChart), new FrameworkPropertyMetadata(1000.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty IdealQProperty = DependencyProperty.Register(nameof(IdealQ), typeof(double), typeof(IprDrawdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ActualQProperty = DependencyProperty.Register(nameof(ActualQ), typeof(double), typeof(IprDrawdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty StimulatedQProperty = DependencyProperty.Register(nameof(StimulatedQ), typeof(double), typeof(IprDrawdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty HasResultProperty = DependencyProperty.Register(nameof(HasResult), typeof(bool), typeof(IprDrawdownChart), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public double ReservoirP { get => (double)GetValue(ReservoirPProperty); set => SetValue(ReservoirPProperty, value); }
    public double DeltaP { get => (double)GetValue(DeltaPProperty); set => SetValue(DeltaPProperty, value); }
    public double IdealQ { get => (double)GetValue(IdealQProperty); set => SetValue(IdealQProperty, value); }
    public double ActualQ { get => (double)GetValue(ActualQProperty); set => SetValue(ActualQProperty, value); }
    public double StimulatedQ { get => (double)GetValue(StimulatedQProperty); set => SetValue(StimulatedQProperty, value); }
    public bool HasResult { get => (bool)GetValue(HasResultProperty); set => SetValue(HasResultProperty, value); }

    private Point? _hoverPos;

    public IprDrawdownChart()
    {
        MinHeight = 270;
        ClipToBounds = true;
        Cursor = Cursors.Cross;
        Loaded += (_, _) => ThemeService.ThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => ThemeService.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(bool _) => InvalidateVisual();
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); _hoverPos = e.GetPosition(this); InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); _hoverPos = null; InvalidateVisual(); }

    private Brush Res(string key, Color fallback) => TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    private FormattedText Txt(string text, double size, Brush brush, FontWeight? weight = null) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, weight ?? FontWeights.Normal, FontStretches.Normal),
            size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 160 || h < 140) return;

        var bg = Res("ChartBgBrush", Color.FromRgb(9, 17, 33));
        var grid = Res("ChartGridBrush", Color.FromRgb(27, 42, 71));
        var border = Res("BorderBrushX", Color.FromRgb(36, 53, 84));
        var accent = Res("AccentBrush", Color.FromRgb(56, 189, 248));
        var good = Res("GoodBrush", Color.FromRgb(52, 211, 153));
        var warn = Res("WarnBrush", Color.FromRgb(251, 191, 36));
        var text = Res("TextBrush", Color.FromRgb(241, 245, 249));
        var muted = Res("MutedBrush", Color.FromRgb(148, 163, 184));
        var panel = Res("PanelBrush", Color.FromRgb(13, 21, 38));

        dc.DrawRoundedRectangle(bg, new Pen(border, 1), new Rect(0.5, 0.5, w - 1, h - 1), 10, 10);

        if (!HasResult || DeltaP <= 0 || IdealQ <= 0)
        {
            var empty = Txt("Press Calculate to plot Darcy IPR Curves (p_wf vs. Production Rate Q)", 12.5, muted);
            dc.DrawText(empty, new Point((w - empty.Width) / 2, (h - empty.Height) / 2));
            return;
        }

        double left = 68, right = w - 28, top = 36, bottom = h - 40;
        double pw = Math.Max(10, right - left), ph = Math.Max(10, bottom - top);

        double pe = Math.Max(DeltaP + 400, ReservoirP);
        double pwfOp = pe - DeltaP;
        double jActual = ActualQ / DeltaP;
        double jIdeal = IdealQ / DeltaP;
        double jStim = StimulatedQ > 0 ? StimulatedQ / DeltaP : jIdeal;

        double qMax = Math.Max(jIdeal * pe, Math.Max(jStim * pe, jActual * pe)) * 1.08;
        if (qMax <= 0) qMax = 1000;

        double Xq(double q) => left + Math.Clamp(q / qMax, 0, 1) * pw;
        double Yp(double p) => bottom - Math.Clamp(p / pe, 0, 1) * ph;

        dc.DrawText(Txt($"Darcy IPR Curves (p_wf vs. Q)  •  J_actual = {jActual:0.##} vs J_ideal = {jIdeal:0.##} STB/D/psi", 12, text, FontWeights.SemiBold), new Point(14, 10));
        var legS = Txt("-- Acidized", 10.5, warn, FontWeights.SemiBold);
        var legI = Txt("-- Ideal", 10.5, good, FontWeights.SemiBold);
        var legA = Txt("● Actual", 10.5, accent, FontWeights.SemiBold);
        dc.DrawText(legS, new Point(right - legS.Width, 11));
        dc.DrawText(legI, new Point(right - legS.Width - legI.Width - 10, 11));
        dc.DrawText(legA, new Point(right - legS.Width - legI.Width - legA.Width - 20, 11));

        // Gridlines
        var gridPen = new Pen(grid, 1);
        for (int i = 0; i <= 4; i++)
        {
            double f = i / 4.0;
            double y = bottom - f * ph;
            dc.DrawLine(gridPen, new Point(left, y), new Point(right, y));
            var pLbl = Txt($"{pe * f:0} psi", 10, muted);
            dc.DrawText(pLbl, new Point(left - pLbl.Width - 7, y - pLbl.Height / 2));

            double x = left + f * pw;
            dc.DrawLine(gridPen, new Point(x, top), new Point(x, bottom));
            var qLbl = Txt($"{qMax * f:0}", 10, muted);
            dc.DrawText(qLbl, new Point(x - qLbl.Width / 2, bottom + 6));
        }
        var xTitle = Txt("Oil Production Rate Q (STB/D)", 10.5, muted);
        dc.DrawText(xTitle, new Point(left + (pw - xTitle.Width) / 2, h - 18));

        // IPR Lines: (0, pe) -> (J * pe, 0)
        dc.DrawLine(new Pen(good, 2.0) { DashStyle = DashStyles.Dash }, new Point(Xq(0), Yp(pe)), new Point(Xq(jIdeal * pe), Yp(0)));
        if (StimulatedQ > 0)
            dc.DrawLine(new Pen(warn, 2.0) { DashStyle = DashStyles.DashDot }, new Point(Xq(0), Yp(pe)), new Point(Xq(jStim * pe), Yp(0)));
        dc.DrawLine(new Pen(accent, 2.8), new Point(Xq(0), Yp(pe)), new Point(Xq(jActual * pe), Yp(0)));

        // Operating Point Marker at current pwf
        double ox = Xq(ActualQ), oy = Yp(pwfOp);
        dc.DrawLine(new Pen(muted, 1) { DashStyle = DashStyles.Dot }, new Point(left, oy), new Point(ox, oy));
        dc.DrawLine(new Pen(muted, 1) { DashStyle = DashStyles.Dot }, new Point(ox, oy), new Point(ox, bottom));
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(48, 56, 189, 248)), null, new Point(ox, oy), 12, 12);
        dc.DrawEllipse(accent, new Pen(panel, 2), new Point(ox, oy), 5.5, 5.5);

        var opTxt = Txt($"Operating: Q={ActualQ:0.#} STB/D @ p_wf={pwfOp:0} psi", 10.5, text, FontWeights.SemiBold);
        double bx = ox + 12;
        if (bx + opTxt.Width + 14 > right) bx = ox - opTxt.Width - 24;
        dc.DrawRoundedRectangle(panel, new Pen(accent, 1.2), new Rect(bx, oy - 13, opTxt.Width + 12, opTxt.Height + 6), 5, 5);
        dc.DrawText(opTxt, new Point(bx + 6, oy - 10));

        // Hover horizontal pressure crosshair
        if (_hoverPos is Point hp && hp.X >= left && hp.X <= right && hp.Y >= top && hp.Y <= bottom)
        {
            double pHover = Math.Clamp((bottom - hp.Y) / ph * pe, 0, pe);
            double dpH = pe - pHover;
            double qActH = jActual * dpH, qIdH = jIdeal * dpH;
            dc.DrawLine(new Pen(warn, 1.1) { DashStyle = DashStyles.Dot }, new Point(left, hp.Y), new Point(right, hp.Y));
            dc.DrawEllipse(accent, new Pen(panel, 1.5), new Point(Xq(qActH), hp.Y), 4.2, 4.2);
            dc.DrawEllipse(good, new Pen(panel, 1.5), new Point(Xq(qIdH), hp.Y), 4.2, 4.2);

            var tip = Txt($"p_wf = {pHover:0} psi  (ΔP={dpH:0})  |  Actual: {qActH:0.#} STB/D  |  Ideal: {qIdH:0.#} STB/D", 10.5, text, FontWeights.SemiBold);
            double tx = Math.Clamp(left + (pw - tip.Width) / 2 - 6, left + 4, right - tip.Width - 16);
            dc.DrawRoundedRectangle(panel, new Pen(warn, 1.2), new Rect(tx, top + 4, tip.Width + 12, tip.Height + 6), 5, 5);
            dc.DrawText(tip, new Point(tx + 6, top + 7));
        }
    }
}

/// <summary>
/// Compact visual breakdown of Skin Components (Sfm, Sc_cor, Spp, St) and Drawdown Utilization (ΔP_eff vs ΔP_skin).
/// </summary>
public sealed class SkinBreakdownChart : FrameworkElement
{
    public static readonly DependencyProperty SfmProperty = DependencyProperty.Register(nameof(Sfm), typeof(double), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ScCorProperty = DependencyProperty.Register(nameof(ScCor), typeof(double), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SppProperty = DependencyProperty.Register(nameof(Spp), typeof(double), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty StProperty = DependencyProperty.Register(nameof(St), typeof(double), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty DeltaPProperty = DependencyProperty.Register(nameof(DeltaP), typeof(double), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(1000.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty DeltaPSkinProperty = DependencyProperty.Register(nameof(DeltaPSkin), typeof(double), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FlowEfficiencyProperty = DependencyProperty.Register(nameof(FlowEfficiency), typeof(double), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty HasResultProperty = DependencyProperty.Register(nameof(HasResult), typeof(bool), typeof(SkinBreakdownChart), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Sfm { get => (double)GetValue(SfmProperty); set => SetValue(SfmProperty, value); }
    public double ScCor { get => (double)GetValue(ScCorProperty); set => SetValue(ScCorProperty, value); }
    public double Spp { get => (double)GetValue(SppProperty); set => SetValue(SppProperty, value); }
    public double St { get => (double)GetValue(StProperty); set => SetValue(StProperty, value); }
    public double DeltaP { get => (double)GetValue(DeltaPProperty); set => SetValue(DeltaPProperty, value); }
    public double DeltaPSkin { get => (double)GetValue(DeltaPSkinProperty); set => SetValue(DeltaPSkinProperty, value); }
    public double FlowEfficiency { get => (double)GetValue(FlowEfficiencyProperty); set => SetValue(FlowEfficiencyProperty, value); }
    public bool HasResult { get => (bool)GetValue(HasResultProperty); set => SetValue(HasResultProperty, value); }

    public SkinBreakdownChart()
    {
        MinHeight = 148;
        ClipToBounds = true;
        Loaded += (_, _) => ThemeService.ThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => ThemeService.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(bool _) => InvalidateVisual();
    private Brush Res(string key, Color fallback) => TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    private FormattedText Txt(string text, double size, Brush brush, FontWeight? weight = null) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable, Segoe UI"), FontStyles.Normal, weight ?? FontWeights.Normal, FontStretches.Normal),
            size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 200 || h < 100) return;

        var bg = Res("ChartBgBrush", Color.FromRgb(9, 17, 33));
        var border = Res("BorderBrushX", Color.FromRgb(36, 53, 84));
        var accent = Res("AccentBrush", Color.FromRgb(56, 189, 248));
        var good = Res("GoodBrush", Color.FromRgb(52, 211, 153));
        var warn = Res("WarnBrush", Color.FromRgb(251, 191, 36));
        var bad = Res("BadBrush", Color.FromRgb(248, 113, 113));
        var text = Res("TextBrush", Color.FromRgb(241, 245, 249));
        var muted = Res("MutedBrush", Color.FromRgb(148, 163, 184));

        dc.DrawRoundedRectangle(bg, new Pen(border, 1), new Rect(0.5, 0.5, w - 1, h - 1), 10, 10);

        if (!HasResult)
        {
            var empty = Txt("Run Calculate to view Skin Component Breakdown & Drawdown Utilization", 12, muted);
            dc.DrawText(empty, new Point((w - empty.Width) / 2, (h - empty.Height) / 2));
            return;
        }

        double midX = w * 0.54;
        dc.DrawLine(new Pen(border, 1), new Point(midX, 12), new Point(midX, h - 12));

        dc.DrawText(Txt("Skin Component Breakdown", 11.5, text, FontWeights.SemiBold), new Point(14, 10));
        var items = new (string Label, double Val, Brush Bar)[]
        {
            ("S_fm (Formation)", Sfm, Sfm < 0 ? good : warn),
            ("(S_c)cor (Perf.)", ScCor, accent),
            ("S_pp (Partial Pen.)", Spp, accent),
            ("S_t (Total Skin)", St, St < 0 ? good : (St > 5 ? bad : warn))
        };

        double maxAbs = Math.Max(2.0, items.Max(x => Math.Abs(x.Val)));
        double barLeft = 128, barRight = midX - 58;
        double barSpan = Math.Max(40, barRight - barLeft);
        bool hasNeg = items.Any(x => x.Val < 0);
        double zeroX = hasNeg ? barLeft + barSpan * 0.32 : barLeft;

        dc.DrawLine(new Pen(muted, 1) { DashStyle = DashStyles.Dash }, new Point(zeroX, 32), new Point(zeroX, h - 14));

        for (int i = 0; i < items.Length; i++)
        {
            double y = 34 + i * 26;
            dc.DrawText(Txt(items[i].Label, 11, i == 3 ? text : muted, i == 3 ? FontWeights.SemiBold : FontWeights.Normal), new Point(14, y + 1));

            double val = items[i].Val;
            double bw = Math.Abs(val) / maxAbs * (val >= 0 ? (barRight - zeroX) : (zeroX - barLeft));
            bw = Math.Max(val == 0 ? 2 : 4, bw);
            double bx = val >= 0 ? zeroX : zeroX - bw;
            dc.DrawRoundedRectangle(items[i].Bar, null, new Rect(bx, y + 2, bw, 15), 3.5, 3.5);

            var vTxt = Txt($"{val:+0.##;-0.##;0}", 11, text, FontWeights.SemiBold);
            dc.DrawText(vTxt, new Point(barRight + 8, y + 1));
        }

        double rx = midX + 16, rw = Math.Max(80, w - rx - 16);
        dc.DrawText(Txt("Pressure Drawdown Utilization", 11.5, text, FontWeights.SemiBold), new Point(rx, 10));

        double dp = Math.Max(1, DeltaP);
        double dpSkin = DeltaPSkin;
        double effFrac = Math.Clamp((dp - dpSkin) / dp, 0, 1);
        double skinFrac = Math.Clamp(dpSkin / dp, 0, 1);

        dc.DrawRoundedRectangle(border, null, new Rect(rx, 36, rw, 22), 5, 5);
        if (effFrac > 0) dc.DrawRoundedRectangle(good, null, new Rect(rx, 36, rw * effFrac, 22), 5, 5);
        if (skinFrac > 0) dc.DrawRoundedRectangle(bad, null, new Rect(rx + rw * effFrac, 36, rw * skinFrac, 22), 5, 5);

        string dpSummary = dpSkin >= 0
            ? $"Effective: {Math.Max(0, dp - dpSkin):0.#} psi ({effFrac * 100:0}%)   •   Lost to Skin: {dpSkin:0.#} psi ({skinFrac * 100:0}%)"
            : $"Stimulated gain: {Math.Abs(dpSkin):0.#} psi extra effective drawdown";
        dc.DrawText(Txt(dpSummary, 10.5, muted), new Point(rx, 63));

        dc.DrawText(Txt($"Flow Efficiency Gauge  (FE = {FlowEfficiency:0.###})", 11.5, text, FontWeights.SemiBold), new Point(rx, 88));
        double gaugeY = 112;
        dc.DrawRoundedRectangle(border, null, new Rect(rx, gaugeY, rw, 14), 7, 7);
        double feRatio = Math.Clamp(FlowEfficiency / 1.5, 0, 1);
        var feBrush = FlowEfficiency >= 1.0 ? good : (FlowEfficiency >= 0.7 ? accent : (FlowEfficiency >= 0.5 ? warn : bad));
        dc.DrawRoundedRectangle(feBrush, null, new Rect(rx, gaugeY, Math.Max(8, rw * feRatio), 14), 7, 7);

        double idealTickX = rx + rw * (1.0 / 1.5);
        dc.DrawLine(new Pen(text, 1.5), new Point(idealTickX, gaugeY - 3), new Point(idealTickX, gaugeY + 17));
        dc.DrawText(Txt("1.0 (Ideal)", 9.5, muted), new Point(idealTickX - 20, gaugeY + 17));
    }
}
