using WCI.Core;

namespace WCI.Schematics;

/// <summary>
/// Builds a detailed engineering wellbore, casing program, and completion schematic from the selected assembly.
/// Includes surface wellhead/Christmas tree, telescopic casing strings with cement sheaths and TOC,
/// depth gridlines, downhole completion accessories (SSSV, SSD, packers, blast joints, gas-lift mandrels,
/// perforation tunnels), engineering callouts with leader lines, and a bottom legend/title block.
/// </summary>
public static class SchematicBuilder
{
    private static readonly string[] ZoneFills = { "#E8C66B", "#6EB8D1", "#A88FD8", "#7CC88E" };
    private static readonly string[] ZoneStrokes = { "#B58A28", "#2B7A96", "#6D4FA8", "#3D8B51" };

    private const double CanvasW = 920;
    private const double CanvasH = 1080;
    private const double Cx = 415;           // Wellbore centerline X
    private const double SurfHalf = 112;     // Surface casing half-width
    private const double InterHalf = 92;     // Intermediate casing half-width
    private const double ProdHalf = 72;      // Production casing half-width
    private const double WallThk = 7.5;      // Visual steel wall thickness

    public static SchematicModel Build(WellInput w, AssemblyCandidate asm, Dictionary<string, double>? depthOverrides = null)
    {
        string wellName = string.IsNullOrWhiteSpace(w.WellName) ? "Well" : w.WellName;
        var m = new SchematicModel
        {
            Width = CanvasW,
            Height = CanvasH,
            Title = $"{wellName} — Wellbore & Casing Completion Schematic",
            Subtitle = $"{asm.Label}  |  Field: {(string.IsNullOrWhiteSpace(w.Field) ? "Unspecified" : w.Field)}  |  {w.Lithology} ({w.Fluid})"
        };

        int n = Math.Clamp(w.ZoneCount, 1, 4);
        var rawZones = w.Zones.Take(n).ToArray();
        bool depthTrue = rawZones.All(z => z.TopFt.HasValue && z.BottomFt.HasValue);
        m.Conceptual = !depthTrue;

        // Sort zones shallow-to-deep when depths are supplied so index 0 is ALWAYS shallowest and index n-1 is ALWAYS deepest
        var zs = depthTrue
            ? rawZones.OrderBy(z => z.TopFt!.Value).ToArray()
            : rawZones;

        // ---- Depth axis mapping
        // We show from surface (0 ft) when telescopic casing is specified, or focused window if no surface casing
        double top = 0, bot;
        double[] zt = new double[n], zb = new double[n];
        const double yTop = 148;    // Below title header & wellhead/Christmas tree
        const double yBot = 955;    // Above bottom legend & title block

        bool hasUpperCasing = w.SurfaceCasingShoeFt.HasValue || w.IntermediateCasingShoeFt.HasValue;
        if (depthTrue)
        {
            double minZ = zs.Min(z => z.TopFt!.Value);
            double maxZ = zs.Max(z => z.BottomFt!.Value);
            top = hasUpperCasing ? 0 : Math.Max(0, minZ - Math.Max(200, 0.30 * (maxZ - minZ)));
            bot = w.MdFt.HasValue && w.MdFt > maxZ ? Math.Max(w.MdFt.Value, maxZ + 80) : maxZ + 140;
            for (int i = 0; i < n; i++) { zt[i] = zs[i].TopFt!.Value; zb[i] = zs[i].BottomFt!.Value; }
            m.ScaleNote = $"Depth-true vertical scale: {(yBot - yTop) / Math.Max(1, bot - top):0.000} px/ft ({top:0}–{bot:0} ft MD)  •  Horizontal diameters symbolic";
        }
        else
        {
            top = 0;
            double span = 120, gap = 55, start = 420;
            for (int i = 0; i < n; i++) { zt[i] = start + i * (span + gap); zb[i] = zt[i] + span; }
            bot = zb[^1] + 130;
            m.ScaleNote = "CONCEPTUAL — NOT TO SCALE. Enter zone depths in Stage 5 for a depth-true casing & completion schematic.";
            m.Notes.Add("Zone depths missing: component positions are schematic placeholders.");
        }

        m.TopY = yTop;
        m.BottomY = yBot;
        m.TopDepthFt = top;
        m.BottomDepthFt = bot;

        double Y(double d) => yTop + Math.Clamp((d - top) / Math.Max(1, bot - top), 0, 1) * (yBot - yTop);
        double Ov(string key, double def) => depthOverrides != null && depthOverrides.TryGetValue(key, out var v) ? v : def;

        string ifc = asm.InterfaceId ?? "A.CASED";
        string flow = asm.FlowId ?? "B.TUBING_PACKER";
        string zon = asm.ZonalId ?? "C.SINGLE";

        // ---- 1. Engineering Sheet Frame & Header Banner
        m.Shapes.Add(Rect("Frame", 12, 12, CanvasW - 24, CanvasH - 24, "#FFFFFF", "#CBD5E1", 1.2));
        m.Shapes.Add(Rect("Frame", 12, 12, CanvasW - 24, 62, "#0F1D36", "#0F1D36", 1));
        m.Shapes.Add(Txt("Labels", m.Title, 28, 38, 15.5, true, "start", "#FFFFFF"));
        m.Shapes.Add(Txt("Labels", m.Subtitle, 28, 57, 10.5, false, "start", "#93C5FD"));
        m.Shapes.Add(Txt("Labels", "UNIVERSITY OF KIRKUK • COLLEGE OF ENGINEERING", CanvasW - 26, 36, 9.5, true, "end", "#E2E8F0"));
        m.Shapes.Add(Txt("Labels", "Department of Petroleum Engineering • WCI", CanvasW - 26, 54, 9.0, false, "end", "#7DD3FC"));
        m.Shapes.Add(Txt("Labels", m.ScaleNote, 28, 88, 9.5, false, "start", "#475569"));

        // ---- 2. Depth Ruler & Horizontal Gridlines
        int ticks = 10;
        for (int k = 0; k <= ticks; k++)
        {
            double d = top + (bot - top) * k / ticks;
            double yy = Y(d);
            // subtle horizontal gridline across formation area
            m.Shapes.Add(Ln("Ruler", 118, yy, 685, yy, "", 0.6, true, "#E2E8F0"));
            // major tick
            m.Shapes.Add(Ln("Ruler", 104, yy, 118, yy, "", 1.2, false, "#475569"));
            if (!m.Conceptual)
                m.Shapes.Add(Txt("Ruler", $"{d:0} ft", 98, yy + 3.5, 9.5, k == 0 || k == ticks, "end", "#334155"));
            // minor midpoint tick
            if (k < ticks)
            {
                double ym = Y(d + (bot - top) / (2.0 * ticks));
                m.Shapes.Add(Ln("Ruler", 110, ym, 118, ym, "", 0.8, false, "#94A3B8"));
            }
        }
        m.Shapes.Add(Ln("Ruler", 118, yTop, 118, yBot, "Measured Depth Axis (ft MD)", 1.5, false, "#334155"));
        m.Shapes.Add(Txt("Ruler", "MD (ft)", 98, yTop - 10, 9.5, true, "end", "#0F172A"));

        // Ground / KB datum line
        m.Shapes.Add(Ln("Wellhead", 118, yTop, 685, yTop, "Surface Datum (GL / KB)", 1.8, false, "#334155"));
        m.Shapes.Add(Txt("Wellhead", top <= 1 ? "0 ft (GL/KB)" : $"{top:0} ft MD", 124, yTop - 5, 9, true, "start", "#334155"));

        // ---- 3. Surface Wellhead & Christmas Tree Symbol
        DrawWellhead(m, Cx, yTop);

        // ---- 4. Formation / Pay Zone Bands
        var formHatch = w.Lithology == Lithology.Sandstone ? HatchPattern.FormationSand : HatchPattern.FormationCarbonate;
        for (int i = 0; i < n; i++)
        {
            double zy1 = Y(zt[i]), zy2 = Y(zb[i]);
            double zh = Math.Max(14, zy2 - zy1);
            string zTip = $"{zs[i].Name}: {zt[i]:0}–{zb[i]:0} ft MD ({zb[i] - zt[i]:0} ft gross){(depthTrue ? "" : " [placeholder]")}";
            m.Shapes.Add(new Shape
            {
                Kind = ShapeKind.Rect, Layer = "Zones", Name = zs[i].Name, Tooltip = zTip,
                X1 = 122, Y1 = zy1, X2 = 558, Y2 = zh,
                Fill = ZoneFills[i % ZoneFills.Length], Opacity = 0.24,
                Stroke = ZoneStrokes[i % ZoneStrokes.Length], StrokeWidth = 1.2,
                Hatch = formHatch
            });
            // Left zone tag pill
            m.Shapes.Add(Txt("Zones", zs[i].Name, 128, zy1 + Math.Min(15, zh / 2 + 4), 10, true, "start", ZoneStrokes[i % ZoneStrokes.Length]));
            if (depthTrue)
                m.Shapes.Add(Txt("Zones", $"{zt[i]:0}–{zb[i]:0} ft", 128, zy1 + Math.Min(28, zh / 2 + 16), 8.8, false, "start", "#475569"));
        }

        // ---- 5. Telescopic Casing Program & Cement Sheaths
        double prodShoe = Ov("casingShoe", w.CasingShoeFt ?? (ifc == "A.CASED" ? bot - 20 : zt[0] - 30));
        double prodEnd = ifc == "A.CASED" ? Math.Min(prodShoe, bot - 15) : Math.Min(prodShoe, zt[0] - 10);
        prodEnd = Math.Clamp(prodEnd, top + 60, bot - 15);
        double openBot = bot - 15;

        // Track right-side callout Y slots to avoid overlapping annotations
        var rightCallouts = new List<(double y, string title, string sub, string color)>();

        // 5a. Surface Casing (when supplied or in conceptual mode with default reference)
        if (w.SurfaceCasingShoeFt.HasValue && w.SurfaceCasingShoeFt.Value > top)
        {
            double surfShoe = Math.Min(w.SurfaceCasingShoeFt.Value, prodEnd - 30);
            double sy = Y(surfShoe);
            // Cement sheath outside surface casing (to surface)
            AddCementBand(m, Cx - SurfHalf - 16, yTop, 16, sy - yTop, "Surface casing cement sheath (to surface)");
            AddCementBand(m, Cx + SurfHalf, yTop, 16, sy - yTop, "Surface casing cement sheath (to surface)");
            // Steel walls
            AddCasingWalls(m, Cx, SurfHalf, WallThk, yTop, sy, "#475569", $"Surface casing {FmtOd(w.SurfaceCasingOdIn, "13-3/8\"")} @ {surfShoe:0} ft MD");
            AddShoeTriangles(m, Cx, SurfHalf, sy, "#334155");
            rightCallouts.Add((sy, $"Surface Csg {FmtOd(w.SurfaceCasingOdIn, "13-3/8\"")}", $"Shoe @ {surfShoe:0} ft MD (cmt to surf)", "#334155"));
        }

        // 5b. Intermediate Casing (when supplied)
        if (w.IntermediateCasingShoeFt.HasValue && w.IntermediateCasingShoeFt.Value > top)
        {
            double interShoe = Math.Min(w.IntermediateCasingShoeFt.Value, prodEnd - 20);
            double iy = Y(interShoe);
            double interToc = Math.Max(top, (w.SurfaceCasingShoeFt ?? top) - 100);
            AddCementBand(m, Cx - InterHalf - 13, Y(interToc), 13, iy - Y(interToc), "Intermediate casing cement sheath");
            AddCementBand(m, Cx + InterHalf, Y(interToc), 13, iy - Y(interToc), "Intermediate casing cement sheath");
            AddCasingWalls(m, Cx, InterHalf, WallThk, yTop, iy, "#334155", $"Intermediate casing {FmtOd(w.IntermediateCasingOdIn, "9-5/8\"")} @ {interShoe:0} ft MD");
            AddShoeTriangles(m, Cx, InterHalf, iy, "#1E293B");
            rightCallouts.Add((iy, $"Intermediate Csg {FmtOd(w.IntermediateCasingOdIn, "9-5/8\"")}", $"Shoe @ {interShoe:0} ft MD", "#1E293B"));
        }

        // 5c. Production Casing & Cement Sheath (up to TOC)
        double pyEnd = Y(prodEnd);
        double tocFt = w.TopOfCementFt ?? Math.Max(top, prodEnd - 0.55 * (prodEnd - top));
        double pyToc = Y(Math.Clamp(tocFt, top, prodEnd));
        AddCementBand(m, Cx - ProdHalf - 14, pyToc, 14, pyEnd - pyToc, $"Production cement sheath (TOC @ {tocFt:0} ft MD)");
        AddCementBand(m, Cx + ProdHalf, pyToc, 14, pyEnd - pyToc, $"Production cement sheath (TOC @ {tocFt:0} ft MD)");
        // TOC marker line
        m.Shapes.Add(Ln("Cement", Cx - ProdHalf - 22, pyToc, Cx - ProdHalf, pyToc, $"Top of Cement (TOC) @ {tocFt:0} ft MD", 1.5, true, "#64748B"));
        m.Shapes.Add(Txt("Cement", $"TOC {tocFt:0} ft", Cx - ProdHalf - 26, pyToc + 3.5, 8.8, true, "end", "#475569"));

        // Production casing interior background (white clean wellbore bore)
        m.Shapes.Add(Rect("Casing", Cx - ProdHalf + WallThk, yTop, 2 * (ProdHalf - WallThk), pyEnd - yTop, "#F8FAFC", "none", 0));
        string prodSpec = $"Production Csg {FmtOd(w.ProdCasingOdIn, "7\"")}";
        if (!string.IsNullOrWhiteSpace(w.CasingGradeWeight)) prodSpec += $" ({w.CasingGradeWeight})";
        AddCasingWalls(m, Cx, ProdHalf, WallThk, yTop, pyEnd, "#1E293B", $"{prodSpec} — Shoe @ {prodEnd:0} ft MD");
        AddShoeTriangles(m, Cx, ProdHalf, pyEnd, "#0F172A");

        m.Components.Add(new EditableComponent
        {
            Key = "casingShoe",
            Label = ifc == "A.CASED" ? "Production casing bottom" : "Production casing shoe",
            DepthFt = prodEnd,
            IsDefault = !w.CasingShoeFt.HasValue
        });
        rightCallouts.Add((pyEnd, prodSpec, $"Shoe @ {prodEnd:0} ft MD" + (w.ProdCasingIdIn.HasValue ? $" • ID {w.ProdCasingIdIn:0.###}\"" : ""), "#0F172A"));

        // ---- 6. Reservoir Interface (Layer A)
        switch (ifc)
        {
            case "A.OPEN":
                double ohY1 = pyEnd, ohY2 = Y(openBot);
                m.Shapes.Add(Rect("Casing", Cx - ProdHalf + 2, ohY1, 2 * (ProdHalf - 2), ohY2 - ohY1, "#FEF9C3", "none", 0, 0.35));
                m.Shapes.Add(Ln("Casing", Cx - ProdHalf - 4, ohY1, Cx - ProdHalf - 4, ohY2, $"Open-hole wall ({FmtOd(w.OpenHoleDiameterIn, "6-1/8\"")})", 2.0, true, "#92400E"));
                m.Shapes.Add(Ln("Casing", Cx + ProdHalf + 4, ohY1, Cx + ProdHalf + 4, ohY2, $"Open-hole wall ({FmtOd(w.OpenHoleDiameterIn, "6-1/8\"")})", 2.0, true, "#92400E"));
                m.Shapes.Add(Ln("Casing", Cx - ProdHalf - 4, ohY2, Cx + ProdHalf + 4, ohY2, "Open-hole TD", 2.0, false, "#92400E"));
                rightCallouts.Add(((ohY1 + ohY2) / 2, "Open-Hole Pay Interval", $"Uncased {FmtOd(w.OpenHoleDiameterIn, "6-1/8\"")} • TD {bot:0} ft", "#92400E"));
                break;

            case "A.CASED":
                for (int i = 0; i < n; i++)
                {
                    var (pa, pb) = DrawPerforations(m, zs[i], zt[i], zb[i], Y, ProdHalf, w);
                    rightCallouts.Add((Y((pa + pb) / 2), $"Perforations ({zs[i].Name})", $"{pa:0}–{pb:0} ft • {w.ShotsPerFoot?.ToString("0.#") ?? "4"} spf ({w.Phasing})", "#B91C1C"));
                }
                break;

            case "A.SCREEN":
                {
                    double ls = Ov("linerTop", w.LinerTopFt ?? Math.Max(top + 30, prodEnd - 120));
                    m.Components.Add(new EditableComponent { Key = "linerTop", Label = "Liner top (hanger)", DepthFt = ls, IsDefault = !w.LinerTopFt.HasValue });
                    double lHalf = ProdHalf - 20;
                    double ly1 = Y(ls), ly2 = Y(openBot);
                    // Liner hanger slips
                    DrawLinerHanger(m, Cx, ProdHalf - WallThk, lHalf, ly1);
                    // Blank liner pipe
                    AddCasingWalls(m, Cx, lHalf, 5, ly1, Y(zt[0]), "#475569", $"Blank liner {FmtOd(w.LinerOdIn, "5-1/2\"")}");
                    // Wire-wrapped screen across pay
                    double sy1 = Y(zt[0]), sy2 = Y(zb[^1]);
                    m.Shapes.Add(new Shape
                    {
                        Kind = ShapeKind.Rect, Layer = "Casing", Name = "Wire-wrapped screen",
                        X1 = Cx - lHalf, Y1 = sy1, X2 = 2 * lHalf, Y2 = Math.Max(14, sy2 - sy1),
                        Fill = "#CBD5E1", Opacity = 0.55, Stroke = "#334155", StrokeWidth = 1.6,
                        Hatch = HatchPattern.ScreenMesh,
                        Tooltip = $"Wire-wrapped / slotted screen across {zt[0]:0}–{zb[^1]:0} ft MD (slot sizing requires sieve analysis)"
                    });
                    rightCallouts.Add((ly1, $"Liner Hanger {FmtOd(w.LinerOdIn, "5-1/2\"")}", $"Top @ {ls:0} ft MD", "#334155"));
                    rightCallouts.Add(((sy1 + sy2) / 2, "Sand-Control Screen", $"Across {zt[0]:0}–{zb[^1]:0} ft MD", "#0F766E"));
                    break;
                }

            case "A.PERFLINER":
                {
                    double ls = Ov("linerTop", w.LinerTopFt ?? Math.Max(top + 30, prodEnd - 120));
                    m.Components.Add(new EditableComponent { Key = "linerTop", Label = "Liner top (hanger)", DepthFt = ls, IsDefault = !w.LinerTopFt.HasValue });
                    double lHalf = ProdHalf - 18;
                    double ly1 = Y(ls), ly2 = Y(openBot);
                    DrawLinerHanger(m, Cx, ProdHalf - WallThk, lHalf, ly1);
                    AddCementBand(m, Cx - lHalf - 10, ly1 + 10, 10, ly2 - ly1 - 10, "Liner cement sheath");
                    AddCementBand(m, Cx + lHalf, ly1 + 10, 10, ly2 - ly1 - 10, "Liner cement sheath");
                    AddCasingWalls(m, Cx, lHalf, 5.5, ly1, ly2, "#334155", $"Cemented liner {FmtOd(w.LinerOdIn, "5-1/2\"")}");
                    for (int i = 0; i < n; i++)
                    {
                        var (pa, pb) = DrawPerforations(m, zs[i], zt[i], zb[i], Y, lHalf, w);
                        rightCallouts.Add((Y((pa + pb) / 2), $"Liner Perfs ({zs[i].Name})", $"{pa:0}–{pb:0} ft • {w.ShotsPerFoot?.ToString("0.#") ?? "4"} spf", "#B91C1C"));
                    }
                    rightCallouts.Add((ly1, $"Cemented Liner Hanger", $"Top @ {ls:0} ft MD", "#334155"));
                    break;
                }
        }

        // ---- 7. Tubing, Packers, Downhole Accessories & Flow Paths (Layers B/C)
        double PackerDepth(int i) => Ov($"packer{i}", zs[i].PackerAboveFt ?? Math.Max(top + 40, zt[i] - 45));
        void DrawPacker(int i, double x, double halfW, string name)
        {
            double pd = PackerDepth(i);
            m.Components.Add(new EditableComponent { Key = $"packer{i}", Label = $"Packer above {zs[i].Name}", DepthFt = pd, IsDefault = !zs[i].PackerAboveFt.HasValue });
            double yy = Y(pd);
            // Seal element + dual opposing slip wedges (industry-standard packer symbol)
            m.Shapes.Add(Rect("Packers", x - halfW, yy - 7, 2 * halfW, 14, "#1E293B", "#0F172A", 1.3, 0.92, $"{name} @ {pd:0} ft MD"));
            m.Shapes.Add(Ln("Packers", x - halfW, yy - 7, x + halfW, yy + 7, "", 1.2, false, "#94A3B8"));
            m.Shapes.Add(Ln("Packers", x - halfW, yy + 7, x + halfW, yy - 7, "", 1.2, false, "#94A3B8"));
            rightCallouts.Add((yy, name, $"Set @ {pd:0} ft MD", "#0F172A"));
        }

        void DrawTubing(double x, double fromFt, double toFt, string label, double halfW = 10, bool dashed = false)
        {
            double y1 = Y(fromFt), y2 = Y(toFt);
            // tubing bore highlight
            m.Shapes.Add(Rect("Tubing", x - halfW + 2.5, y1, 2 * (halfW - 2.5), Math.Max(2, y2 - y1), "#E0F2FE", "none", 0, 0.6));
            // left & right tubing walls
            m.Shapes.Add(Rect("Tubing", x - halfW, y1, 3.2, Math.Max(2, y2 - y1), "#0369A1", "#0C4A6E", 0.8, 1, label));
            m.Shapes.Add(Rect("Tubing", x + halfW - 3.2, y1, 3.2, Math.Max(2, y2 - y1), "#0369A1", "#0C4A6E", 0.8, 1, label));
        }

        void DrawSssv(double x, double depthFt)
        {
            double yy = Y(depthFt);
            m.Shapes.Add(Rect("Accessories", x - 13, yy - 9, 26, 18, "#DC2626", "#7F1D1D", 1.2, 0.9, $"Subsurface Safety Valve (SSSV) @ {depthFt:0} ft MD"));
            m.Shapes.Add(Txt("Accessories", "SSSV", x, yy + 3.2, 7.5, true, "middle", "#FFFFFF"));
            rightCallouts.Add((yy, "Subsurface Safety Valve", $"SCSSV @ {depthFt:0} ft MD", "#B91C1C"));
        }

        void DrawSsd(double x, double depthFt)
        {
            double yy = Y(depthFt);
            m.Shapes.Add(Rect("Accessories", x - 12, yy - 7, 24, 14, "#0284C7", "#0C4A6E", 1.0, 0.9, $"Sliding Side Door (SSD) @ {depthFt:0} ft MD"));
            m.Shapes.Add(Txt("Accessories", "SSD", x, yy + 3, 7, true, "middle", "#FFFFFF"));
        }

        void DrawFlowUp(double x, double fromFt, double toFt, string tip, string color = "#0284C7")
        {
            // Draw 2–3 evenly spaced flow arrows for clarity
            int arrows = 3;
            double span = fromFt - toFt;
            if (span < 40)
            {
                m.Shapes.Add(Arr("Flow", x, Y(fromFt), x, Y(toFt), tip, color, 2.2));
                return;
            }
            for (int k = 0; k < arrows; k++)
            {
                double a = fromFt - span * (k + 0.15) / arrows;
                double b = fromFt - span * (k + 0.78) / arrows;
                m.Shapes.Add(Arr("Flow", x, Y(a), x, Y(b), tip, color, 2.2));
            }
        }

        double InflowFt(int i) => (zt[i] + zb[i]) / 2.0;
        string tubLabel = $"Production tubing {FmtOd(w.TubingOdIn, "2-7/8\"")}";
        double innerWallHalf = ProdHalf - WallThk - 1;

        bool multi = n >= 2;
        if (!multi)
        {
            double landing = Ov("tubingLanding", w.TubingLandingFt ?? Math.Max(top + 50, zt[0] - 35));
            switch (flow)
            {
                case "B.CASING":
                    DrawFlowUp(Cx, InflowFt(0), top + 20, "Production through casing (Fig 1-8)", "#0284C7");
                    break;

                case "B.CASING_TUBING":
                    DrawTubing(Cx, top, landing, tubLabel);
                    DrawNoGo(m, Cx, Y(landing));
                    if (w.SafetyShutInRequired) DrawSssv(Cx, top + (landing - top) * 0.18);
                    DrawFlowUp(Cx, landing, top + 25, "Tubing flow", "#0284C7");
                    DrawFlowUp(Cx + 36, InflowFt(0), top + 40, "Annulus flow", "#0D9488");
                    AddTubingComponent(m, landing, w);
                    rightCallouts.Add((Y(landing), tubLabel, $"No-go nipple @ {landing:0} ft MD", "#0369A1"));
                    break;

                case "B.TUBING_PACKER":
                    {
                        double pd = PackerDepth(0);
                        DrawPacker(0, Cx, innerWallHalf, "Production Packer");
                        DrawTubing(Cx, top, pd + 25, tubLabel);
                        DrawNoGo(m, Cx, Y(pd + 25));
                        DrawSsd(Cx, Math.Max(top + 60, pd - 65));
                        if (w.SafetyShutInRequired || w.Fluid == FluidType.Gas || w.Corrosive)
                            DrawSssv(Cx, top + (pd - top) * 0.16);
                        DrawFlowUp(Cx, InflowFt(0), top + 25, "Production up tubing", "#0284C7");
                        break;
                    }

                case "B.PUMP":
                    {
                        DrawTubing(Cx, top, landing, tubLabel);
                        m.Shapes.Add(Rect("Tubing", Cx - 13, Y(landing) - 12, 26, 16, "#475569", "#0F172A", 1.2, 1, $"Pump seating nipple @ {landing:0} ft MD"));
                        m.Shapes.Add(Ln("Tubing", Cx, yTop, Cx, Y(landing) - 12, "Sucker-rod string", 1.6, false, "#334155"));
                        double fl = (top + landing) * 0.55;
                        m.Shapes.Add(Ln("Flow", Cx - innerWallHalf, Y(fl), Cx + innerWallHalf, Y(fl), $"Working fluid level @ {fl:0} ft MD", 1.5, true, "#0284C7"));
                        DrawFlowUp(Cx + 32, InflowFt(0), top + 30, "Pumped fluid to surface", "#0284C7");
                        AddTubingComponent(m, landing, w);
                        rightCallouts.Add((Y(fl), "Working Fluid Level", $"Est. @ {fl:0} ft MD", "#0284C7"));
                        rightCallouts.Add((Y(landing), "Pump Seating Nipple", $"Set @ {landing:0} ft MD", "#334155"));
                        break;
                    }

                case "B.GASLIFT":
                    {
                        double pd = PackerDepth(0);
                        DrawPacker(0, Cx, innerWallHalf, "Production Packer");
                        DrawTubing(Cx, top, pd + 25, tubLabel);
                        DrawNoGo(m, Cx, Y(pd + 25));
                        for (int k = 1; k <= 3; k++)
                        {
                            double mdVal = top + (pd - top) * k / 4.0;
                            double my = Y(mdVal);
                            m.Shapes.Add(Rect("Accessories", Cx + 10, my - 9, 15, 18, "#D97706", "#78350F", 1.1, 0.92, $"Side-pocket gas-lift mandrel #{k} @ {mdVal:0} ft MD"));
                            m.Shapes.Add(Txt("Accessories", $"GL{k}", Cx + 17.5, my + 3, 6.8, true, "middle", "#FFFFFF"));
                        }
                        // Lift gas downward arrows in annulus
                        for (int k = 0; k < 3; k++)
                        {
                            double g1 = top + (pd - top) * (k * 0.28 + 0.08);
                            double g2 = top + (pd - top) * (k * 0.28 + 0.23);
                            m.Shapes.Add(Arr("Flow", Cx + 42, Y(g1), Cx + 42, Y(g2), "Injected lift gas (annulus)", "#DC2626", 2.0));
                        }
                        DrawFlowUp(Cx, InflowFt(0), top + 25, "Gas-lifted production up tubing", "#0284C7");
                        rightCallouts.Add((Y(top + (pd - top) * 0.5), "Gas-Lift Mandrels (3)", "Annulus lift-gas injection", "#B45309"));
                        break;
                    }
            }
        }
        else
        {
            // Multi-zone: index 0 = UPPER (shallowest), index n-1 = LOWER (deepest)
            int upper = 0;
            int lower = n - 1;
            switch (zon)
            {
                case "C.ALTERNATE":
                    DrawPacker(upper, Cx, innerWallHalf, $"Upper Packer ({zs[upper].Name})");
                    DrawPacker(lower, Cx, innerWallHalf, $"Lower Packer ({zs[lower].Name})");
                    DrawTubing(Cx, top, PackerDepth(lower) + 20, "Single tubing string (lower zone first)");
                    DrawBlastJoint(m, Cx, zt[upper], zb[upper], Y);
                    DrawFlowUp(Cx, InflowFt(lower), top + 25, "Lower zone produces first; upper zone later", "#0284C7");
                    break;

                case "C.DUAL_SS_SP":
                    DrawPacker(lower, Cx, innerWallHalf, "Single Packer Between Zones");
                    DrawTubing(Cx, top, PackerDepth(lower) + 20, "Tubing string (lower zone)");
                    DrawBlastJoint(m, Cx, zt[upper], zb[upper], Y);
                    DrawFlowUp(Cx, InflowFt(lower), top + 25, $"{zs[lower].Name} via tubing", "#0284C7");
                    DrawFlowUp(Cx + 38, InflowFt(upper), top + 45, $"{zs[upper].Name} via annulus", "#0D9488");
                    break;

                case "C.DUAL_XOVER":
                    DrawPacker(upper, Cx, innerWallHalf, "Upper Dual/X-Over Packer");
                    DrawPacker(lower, Cx, innerWallHalf, "Lower Production Packer");
                    DrawTubing(Cx, top, PackerDepth(lower) + 20, "Single string with cross-over choke");
                    DrawBlastJoint(m, Cx, zt[upper], zb[upper], Y);
                    DrawFlowUp(Cx, InflowFt(lower), top + 25, $"{zs[lower].Name} via tubing", "#0284C7");
                    DrawFlowUp(Cx + 34, InflowFt(upper), top + 45, $"{zs[upper].Name} via cross-over", "#0D9488");
                    break;

                case "C.DUAL_PARALLEL":
                case "C.DUAL_PARALLEL_ALT":
                    {
                        DrawPacker(upper, Cx, innerWallHalf, "Upper Dual Production Packer");
                        DrawPacker(lower, Cx, innerWallHalf, "Lower Production Packer");
                        // Long string -> deepest zone; Short string -> shallowest zone
                        DrawTubing(Cx - 22, top, PackerDepth(lower) + 22, $"Long string ({zs[lower].Name})", 8.5);
                        DrawTubing(Cx + 22, top, PackerDepth(upper) + 22, $"Short string ({zs[upper].Name})", 8.5);
                        DrawBlastJoint(m, Cx - 22, zt[upper], zb[upper], Y);
                        if (w.SafetyShutInRequired)
                        {
                            DrawSssv(Cx - 22, top + (PackerDepth(upper) - top) * 0.16);
                        }
                        DrawFlowUp(Cx - 22, InflowFt(lower), top + 25, $"{zs[lower].Name} via long string", "#0284C7");
                        DrawFlowUp(Cx + 22, InflowFt(upper), top + 25, $"{zs[upper].Name} via short string", "#0D9488");
                        for (int i = 1; i < lower; i++)
                            DrawPacker(i, Cx, innerWallHalf, $"Intermediate Packer ({zs[i].Name})");
                        break;
                    }

                case "C.TRIPLE":
                    {
                        for (int i = 0; i < n; i++) DrawPacker(i, Cx, innerWallHalf, $"Packer above {zs[i].Name}");
                        for (int i = 0; i < n; i++)
                        {
                            double x = Cx - 34 + i * (68.0 / Math.Max(1, n - 1));
                            DrawTubing(x, top, PackerDepth(i) + 18, $"String {i + 1} ({zs[i].Name})", 6.5);
                            DrawFlowUp(x, InflowFt(i), top + 25, $"{zs[i].Name} via string {i + 1}", i % 2 == 0 ? "#0284C7" : "#0D9488");
                        }
                        break;
                    }

                case "C.PWC":
                    {
                        AddCementBand(m, Cx - innerWallHalf, yTop, 2 * innerWallHalf, Y(zb[^1]) - yTop, "Full-column cement around PWC tubingless strings");
                        for (int i = 0; i < n; i++)
                        {
                            double x = Cx - 34 + i * (68.0 / Math.Max(1, n - 1));
                            DrawTubing(x, top, zt[i] + 20, $"Cemented string {i + 1} ({zs[i].Name})", 6.5);
                            DrawFlowUp(x, InflowFt(i), top + 25, $"{zs[i].Name} via PWC string {i + 1}", "#0284C7");
                        }
                        break;
                    }
            }
        }

        // ---- 8. Right-side Engineering Callouts with Leader Lines (De-overlapped)
        DrawCallouts(m, rightCallouts, Cx + ProdHalf + 24, 695, yTop + 12, yBot - 12);

        // ---- 9. Bottom Engineering Legend & Summary Strip
        DrawLegend(m, yBot + 16, w, asm);

        return m;
    }

    // ---------- Drawing Helpers
    private static void DrawWellhead(SchematicModel m, double cx, double yGround)
    {
        // Casing head spool + tubing head + master valve + wing valves
        m.Shapes.Add(Rect("Wellhead", cx - 34, yGround - 12, 68, 12, "#475569", "#1E293B", 1.2, 1, "Casing head flange"));
        m.Shapes.Add(Rect("Wellhead", cx - 22, yGround - 24, 44, 12, "#64748B", "#1E293B", 1.2, 1, "Tubing head spool"));
        m.Shapes.Add(Rect("Wellhead", cx - 10, yGround - 44, 20, 20, "#0284C7", "#0C4A6E", 1.2, 1, "Christmas tree / Master valve"));
        // Wing valve arms
        m.Shapes.Add(Ln("Wellhead", cx - 38, yGround - 34, cx + 38, yGround - 34, "Production & kill wing arms", 3, false, "#0C4A6E"));
        m.Shapes.Add(new Shape { Kind = ShapeKind.Ellipse, Layer = "Wellhead", Name = "Wing valve L", Tooltip = "Kill wing valve", X1 = cx - 44, Y1 = yGround - 40, X2 = 12, Y2 = 12, Fill = "#0EA5E9", Stroke = "#0C4A6E", StrokeWidth = 1.2 });
        m.Shapes.Add(new Shape { Kind = ShapeKind.Ellipse, Layer = "Wellhead", Name = "Wing valve R", Tooltip = "Production wing valve", X1 = cx + 32, Y1 = yGround - 40, X2 = 12, Y2 = 12, Fill = "#0EA5E9", Stroke = "#0C4A6E", StrokeWidth = 1.2 });
        // Crown cap
        m.Shapes.Add(Rect("Wellhead", cx - 14, yGround - 50, 28, 6, "#1E293B", "#0F172A", 1, 1, "Tree cap"));
    }

    private static void AddCasingWalls(SchematicModel m, double cx, double halfW, double wallThk, double y1, double y2, string fill, string tip)
    {
        double h = Math.Max(2, y2 - y1);
        m.Shapes.Add(Rect("Casing", cx - halfW, y1, wallThk, h, fill, "#0F172A", 0.9, 1, tip));
        m.Shapes.Add(Rect("Casing", cx + halfW - wallThk, y1, wallThk, h, fill, "#0F172A", 0.9, 1, tip));
    }

    private static void AddShoeTriangles(SchematicModel m, double cx, double halfW, double y, string color)
    {
        m.Shapes.Add(new Shape { Kind = ShapeKind.Polygon, Layer = "Casing", Name = "Casing shoe L", Tooltip = "Casing shoe", Fill = color, Stroke = color, Points = { (cx - halfW, y), (cx - halfW - 11, y), (cx - halfW, y - 11) } });
        m.Shapes.Add(new Shape { Kind = ShapeKind.Polygon, Layer = "Casing", Name = "Casing shoe R", Tooltip = "Casing shoe", Fill = color, Stroke = color, Points = { (cx + halfW, y), (cx + halfW + 11, y), (cx + halfW, y - 11) } });
    }

    private static void AddCementBand(SchematicModel m, double x, double y, double w, double h, string tip)
    {
        if (h < 2) return;
        m.Shapes.Add(new Shape
        {
            Kind = ShapeKind.Rect, Layer = "Cement", Name = "Cement sheath", Tooltip = tip,
            X1 = x, Y1 = y, X2 = w, Y2 = h,
            Fill = "#CBD5E1", Opacity = 0.65, Stroke = "#94A3B8", StrokeWidth = 0.8,
            Hatch = HatchPattern.Cement
        });
    }

    private static void DrawLinerHanger(SchematicModel m, double cx, double outerHalf, double linerHalf, double y)
    {
        double gap = outerHalf - linerHalf;
        if (gap < 4) return;
        m.Shapes.Add(Rect("Casing", cx - outerHalf, y - 6, gap, 14, "#64748B", "#1E293B", 1, 1, "Liner hanger & packer"));
        m.Shapes.Add(Rect("Casing", cx + linerHalf, y - 6, gap, 14, "#64748B", "#1E293B", 1, 1, "Liner hanger & packer"));
    }

    private static (double pa, double pb) DrawPerforations(SchematicModel m, ZoneInput z, double zt, double zb, Func<double, double> Y, double wallHalf, WellInput w)
    {
        double a = z.PerfTopFt ?? zt + 0.15 * (zb - zt);
        double b = z.PerfBottomFt ?? zb - 0.15 * (zb - zt);
        int count = Math.Clamp((int)Math.Round((Y(b) - Y(a)) / 12.0), 5, 14);
        string tip = $"Perforations ({z.Name}): {a:0}–{b:0} ft MD • {w.ShotsPerFoot?.ToString("0.#") ?? "4"} spf, {w.PerfMethod}";
        for (int i = 0; i < count; i++)
        {
            double yy = Y(a + (b - a) * (i + 0.5) / count);
            // Left perforation tunnel cone
            m.Shapes.Add(new Shape
            {
                Kind = ShapeKind.Polygon, Layer = "Perfs", Name = "Perforation", Tooltip = tip,
                Fill = "#DC2626", Stroke = "#991B1B", StrokeWidth = 0.8,
                Points = { (Cx - wallHalf + 2, yy - 2.6), (Cx - wallHalf - 28, yy), (Cx - wallHalf + 2, yy + 2.6) }
            });
            // Right perforation tunnel cone
            m.Shapes.Add(new Shape
            {
                Kind = ShapeKind.Polygon, Layer = "Perfs", Name = "Perforation", Tooltip = tip,
                Fill = "#DC2626", Stroke = "#991B1B", StrokeWidth = 0.8,
                Points = { (Cx + wallHalf - 2, yy - 2.6), (Cx + wallHalf + 28, yy), (Cx + wallHalf - 2, yy + 2.6) }
            });
        }
        return (a, b);
    }

    private static void DrawNoGo(SchematicModel m, double x, double y) =>
        m.Shapes.Add(Rect("Accessories", x - 12, y - 5, 24, 10, "#334155", "#0F172A", 1, 1, "Landing / no-go nipple"));

    private static void DrawBlastJoint(SchematicModel m, double x, double zt, double zb, Func<double, double> Y)
    {
        double y1 = Y(zt), y2 = Y(zb);
        m.Shapes.Add(new Shape
        {
            Kind = ShapeKind.Rect, Layer = "Accessories", Name = "Blast joint",
            X1 = x - 13, Y1 = y1, X2 = 26, Y2 = Math.Max(16, y2 - y1),
            Fill = "#94A3B8", Opacity = 0.85, Stroke = "#1E293B", StrokeWidth = 1.3,
            Hatch = HatchPattern.BlastJoint,
            Tooltip = $"Thick-wall blast joint opposite upper producing zone ({zt:0}–{zb:0} ft MD)"
        });
    }

    private static void AddTubingComponent(SchematicModel m, double landing, WellInput w) =>
        m.Components.Add(new EditableComponent { Key = "tubingLanding", Label = "Tubing landing", DepthFt = landing, IsDefault = !w.TubingLandingFt.HasValue });

    private static void DrawCallouts(SchematicModel m, List<(double y, string title, string sub, string color)> items, double anchorX, double labelX, double minY, double maxY)
    {
        if (items.Count == 0) return;
        var sorted = items.OrderBy(i => i.y).ToList();
        double minGap = 36;
        double[] placedY = new double[sorted.Count];
        for (int i = 0; i < sorted.Count; i++)
        {
            double target = Math.Clamp(sorted[i].y, minY + 12, maxY - 12);
            if (i > 0 && target < placedY[i - 1] + minGap) target = placedY[i - 1] + minGap;
            placedY[i] = target;
        }
        // Pull back up if overflowing bottom
        if (placedY[^1] > maxY - 10)
        {
            placedY[^1] = maxY - 10;
            for (int i = placedY.Length - 2; i >= 0; i--)
                if (placedY[i] > placedY[i + 1] - minGap) placedY[i] = placedY[i + 1] - minGap;
        }

        for (int i = 0; i < sorted.Count; i++)
        {
            var (origY, title, sub, color) = sorted[i];
            double ly = placedY[i];
            double midX = labelX - 18;
            // Leader line from wellbore feature to right callout box
            m.Shapes.Add(Ln("Labels", anchorX, origY, midX, ly, "", 1.0, false, "#94A3B8"));
            m.Shapes.Add(Ln("Labels", midX, ly, labelX - 4, ly, "", 1.0, false, color));
            m.Shapes.Add(new Shape { Kind = ShapeKind.Ellipse, Layer = "Labels", X1 = anchorX - 2.5, Y1 = origY - 2.5, X2 = 5, Y2 = 5, Fill = color, Stroke = color });
            // Label card
            m.Shapes.Add(Rect("Labels", labelX - 2, ly - 14, CanvasW - labelX - 20, 29, "#F8FAFC", "#CBD5E1", 0.9, 0.96));
            m.Shapes.Add(Rect("Labels", labelX - 2, ly - 14, 3.5, 29, color, color, 0));
            m.Shapes.Add(Txt("Labels", title, labelX + 7, ly - 2, 9.5, true, "start", "#0F172A"));
            m.Shapes.Add(Txt("Labels", sub, labelX + 7, ly + 10, 8.5, false, "start", "#475569"));
        }
    }

    private static void DrawLegend(SchematicModel m, double y, WellInput w, AssemblyCandidate asm)
    {
        m.Shapes.Add(Rect("Frame", 24, y, CanvasW - 48, 82, "#F8FAFC", "#CBD5E1", 1));
        m.Shapes.Add(Txt("Labels", "ENGINEERING LEGEND", 36, y + 18, 9.5, true, "start", "#0F1D36"));

        void Swatch(double sx, double sy, string fill, string stroke, string text, HatchPattern hatch = HatchPattern.None)
        {
            m.Shapes.Add(new Shape { Kind = ShapeKind.Rect, Layer = "Labels", X1 = sx, Y1 = sy - 9, X2 = 16, Y2 = 11, Fill = fill, Stroke = stroke, StrokeWidth = 1, Hatch = hatch });
            m.Shapes.Add(Txt("Labels", text, sx + 22, sy, 9, false, "start", "#334155"));
        }

        Swatch(36, y + 40, "#1E293B", "#0F172A", "Steel Casing");
        Swatch(145, y + 40, "#CBD5E1", "#94A3B8", "Cement Sheath", HatchPattern.Cement);
        Swatch(275, y + 40, "#0369A1", "#0C4A6E", "Production Tubing");
        Swatch(415, y + 40, "#E8C66B", "#B58A28", "Reservoir Pay Zone");
        Swatch(565, y + 40, "#DC2626", "#991B1B", "Perforations / SSSV");
        Swatch(715, y + 40, "#1E293B", "#0F172A", "Packer / Seals");

        string specLine = $"TD: {(w.MdFt.HasValue ? $"{w.MdFt:0} ft MD" : "N/A")}   •   " +
                          $"Csg: {FmtOd(w.ProdCasingOdIn, "N/A")}   •   " +
                          $"Tbg: {FmtOd(w.TubingOdIn, "N/A")}   •   " +
                          $"Suitability: {asm.Suitability}/100 (Qualitative)";
        m.Shapes.Add(Txt("Labels", specLine, 36, y + 66, 9.2, true, "start", "#1E3A5F"));
        m.Shapes.Add(Txt("Labels", "Prepared for academic & preliminary design review — University of Kirkuk", CanvasW - 36, y + 66, 8.5, false, "end", "#64748B"));
    }

    private static string FmtOd(double? od, string fallback) => od.HasValue ? $"{od.Value:0.###}\"" : fallback;

    private static Shape Ln(string layer, double x1, double y1, double x2, double y2, string tip, double w = 1.5, bool dashed = false, string stroke = "#222222") =>
        new() { Kind = ShapeKind.Line, Layer = layer, Name = tip, Tooltip = tip, X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, StrokeWidth = w, Dashed = dashed, Stroke = stroke };

    private static Shape Rect(string layer, double x, double y, double w, double h, string fill, string stroke, double sw = 1, double op = 1, string tip = "") =>
        new() { Kind = ShapeKind.Rect, Layer = layer, Name = tip, Tooltip = tip, X1 = x, Y1 = y, X2 = w, Y2 = h, Fill = fill, Stroke = stroke, StrokeWidth = sw, Opacity = op };

    private static Shape Arr(string layer, double x1, double y1, double x2, double y2, string tip, string stroke, double sw = 2) =>
        new() { Kind = ShapeKind.Arrow, Layer = layer, Name = tip, Tooltip = tip, X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = stroke, StrokeWidth = sw };

    private static Shape Txt(string layer, string t, double x, double y, double size, bool bold, string anchor, string color = "#222222") =>
        new() { Kind = ShapeKind.Text, Layer = layer, Text = t, X1 = x, Y1 = y, FontSize = size, Bold = bold, Anchor = anchor, Stroke = color };
}
