using WCI.Calculations;
using WCI.Core;
using WCI.Schematics;

namespace WCI.Reporting;

public sealed class ReportData
{
    public WellInput Input { get; set; } = new();
    public RecommendationResult Recommendation { get; set; } = new();
    public Explanation? Explanation { get; set; }
    public EfficiencyResult? Efficiency { get; set; }
    public SchematicModel? Schematic { get; set; }
    public byte[]? SchematicPng { get; set; }
    public byte[]? LogoPng { get; set; }
    public byte[]? UniversityLogoPng { get; set; }
    public byte[]? CollegeLogoPng { get; set; }
    public string UniversityName { get; set; } = "University of Kirkuk";
    public string CollegeName { get; set; } = "College of Engineering";
    public string DepartmentName { get; set; } = "Department of Petroleum Engineering";
    public IReadOnlyList<CompletionOption> Options { get; set; } = new List<CompletionOption>();
    public IReadOnlyList<EquipmentDef> Equipment { get; set; } = new List<EquipmentDef>();
    public string Company { get; set; } = "University of Kirkuk — College of Engineering — Department of Petroleum Engineering";
    public int Revision { get; set; } = 1;
    public DateTime Date { get; set; } = DateTime.Now;
    public const string SourceTitle = "CH2 - Well Completion Operations (49-page reference PDF)";
}

/// <summary>Builds the 14 report sections as neutral blocks so the PDF and Word writers stay in sync.</summary>
public static class ReportContent
{
    // Kind: H1, H2, P, B, T (first row is header), Note, Image
    public sealed record Block(string Kind, string Text = "", IReadOnlyList<string[]>? Rows = null);

    public static List<Block> Build(ReportData d)
    {
        var w = d.Input; var r = d.Recommendation; var b = new List<Block>();
        string V(double? v, string u = "") => v.HasValue ? $"{v.Value:0.###} {u}".Trim() : "Not provided";
        void KV(string h1, string h2, params (string k, string v)[] rows)
        {
            var list = new List<string[]> { new[] { h1, h2 } };
            list.AddRange(rows.Select(x => new[] { x.k, string.IsNullOrWhiteSpace(x.v) ? "Not provided" : x.v }));
            b.Add(new("T", "", list));
        }
        string Name(string? id) => id == null ? "-" : d.Options.FirstOrDefault(o => o.Id == id)?.Name ?? id;

        b.Add(new("H1", "2. Executive Summary"));
        b.Add(new("P", $"Well objective: {w.Objective} ({w.Fluid}, {w.Path}). Evaluation status: {r.Status} — {r.StatusMessage}"));
        if (r.Primary != null)
            b.Add(new("P", $"Recommended completion assembly: {Name(r.Primary.InterfaceId)}; {Name(r.Primary.FlowId)}; {Name(r.Primary.ZonalId)}; Perforating: {Name(r.Primary.PerforationId)}. Qualitative suitability index: {r.Primary.Suitability}/100."));
        b.Add(new("Note", r.Disclaimer));

        b.Add(new("H1", "3. Well Identification & Trajectory"));
        KV("Parameter", "Engineering Value",
           ("Well Name / Number", w.WellName),
           ("Field / Reservoir", $"{w.Field} / {w.Reservoir}".Trim(' ', '/')),
           ("Project Title", w.ProjectName),
           ("Fluid / Objective", $"{w.Fluid} — {w.Objective}"),
           ("Completion Type", w.IsRecompletion ? "Recompletion" : "New Well Completion"),
           ("Well Path", w.Path.ToString()),
           ("Measured Depth (MD)", V(w.MdFt, "ft")),
           ("True Vertical Depth (TVD)", V(w.TvdFt, "ft")),
           ("Prepared By", w.Engineer));

        b.Add(new("H1", "4. Reservoir & Formation Properties"));
        KV("Reservoir Property", "Design Value",
           ("Lithology", w.Lithology.ToString()),
           ("Rock Consolidation", w.Consolidation.ToString()),
           ("Porosity", V(w.PorosityPct, "%")),
           ("Permeability", V(w.PermeabilityMd, "md")),
           ("Reservoir Pressure", V(w.ReservoirPressurePsi, "psi")),
           ("Bottomhole Temperature", V(w.TemperatureF, "°F")),
           ("Net / Gross Pay Thickness", V(w.PayThicknessFt, "ft")),
           ("Compressive Strength", V(w.CompressiveStrengthPsi, "psi")),
           ("Oil Viscosity / Bo", $"{V(w.OilViscosityCp, "cp")} / {V(w.Bo, "RB/STB")}"),
           ("Drive Mechanism", w.Drive.ToString()),
           ("Productive Zones", w.ZoneCount.ToString()));

        b.Add(new("H1", "5. Production Conditions & Challenges"));
        var flags = new[] { (w.Sand, "Sand production"), (w.FormationInstability, "Formation instability"), (w.FormationDamage, "Formation damage"), (w.ExcessWater, "Excess water"), (w.ExcessGas, "Excess gas"),
            (w.WaterConing, "Water coning"), (w.GasConing, "Gas coning"), (w.LowPressure, "Low reservoir pressure"), (w.HighRate, "High production rate"), (w.Corrosive, "Corrosive fluids"),
            (w.ZonalIsolation, "Zonal isolation"), (w.SelectiveStimulation, "Selective stimulation"), (w.ArtificialLift, "Artificial lift"), (w.DifficultWorkover, "Difficult workover") }.Where(x => x.Item1).Select(x => x.Item2).ToList();
        b.Add(new("P", flags.Count == 0 ? "No special production challenges flagged." : "Flagged challenges: " + string.Join("; ", flags) + $". Artificial lift selection: {w.LiftType}."));

        b.Add(new("H1", "6. Completion Selection Methodology"));
        b.Add(new("P", "Candidates are evaluated in four layers: Layer A (Reservoir Interface), Layer B (Flow Configuration), Layer C (Zonal Architecture), and Layer E (Perforation Strategy). Hard exclusion rules cannot be overridden by score. Suitability index = clamp(50 + 8 × net score, 0..100)."));
        foreach (var l in r.Layers.Values)
        {
            b.Add(new("H2", $"Layer {l.Layer} — Status: {l.Status}"));
            if (!string.IsNullOrEmpty(l.Note)) b.Add(new("P", l.Note));
            if (l.Ranked.Count + l.Rejected.Count > 0)
            {
                var rows = new List<string[]> { new[] { "Candidate Option", "Rule Score", "Suitability", "Reference / Exclusion Reason" } };
                rows.AddRange(l.Ranked.Select(x => new[] { x.Option.Name, $"{x.Score:+0.#;-0.#;0}", $"{x.Suitability}/100", $"p.{x.Option.Pages}" }));
                rows.AddRange(l.Rejected.Select(x => new[] { x.Option.Name, "REJECTED", "0/100", x.ExclusionReason }));
                b.Add(new("T", "", rows));
            }
        }

        b.Add(new("H1", "7. Recommended Completion Assembly"));
        if (r.Primary == null) b.Add(new("P", "No recommendation could be issued: " + r.StatusMessage));
        else
        {
            foreach (var id in r.Primary.OptionIds)
            {
                var o = d.Options.FirstOrDefault(x => x.Id == id); if (o == null) continue;
                b.Add(new("H2", $"{o.Name} (p.{o.Pages}{(o.Figure != "" ? ", Fig " + o.Figure : "")})"));
                b.Add(new("P", o.Description));
                foreach (var a in o.Advantages) b.Add(new("B", "Advantage: " + a));
                foreach (var a in o.Limitations) b.Add(new("B", "Limitation: " + a));
            }
            if (d.Explanation != null)
            {
                b.Add(new("H2", "Engineering Justification"));
                foreach (var s in d.Explanation.Supporting) b.Add(new("B", s));
                foreach (var s in d.Explanation.Limiting) b.Add(new("B", "Counter-indication: " + s));
            }
            b.Add(new("H2", "Required Downhole Equipment"));
            var eqRows = new List<string[]> { new[] { "Equipment Component", "Engineering Purpose", "Ref." } };
            eqRows.AddRange(r.Primary.EquipmentIds.Select(e => d.Equipment.FirstOrDefault(x => x.Id == e)).Where(e => e != null).Select(e => new[] { e!.Name, e.Purpose, $"p.{e.Pages}" }));
            b.Add(new("T", "", eqRows));
        }

        b.Add(new("H1", "8. Wellbore, Casing & Completion Schematic"));
        b.Add(new("P", d.Schematic?.ScaleNote ?? "No schematic generated."));
        b.Add(new("Image"));

        b.Add(new("H1", "9. Casing Program & Wellbore Geometry"));
        KV("Tubular / Depth Parameter", "Specification",
           ("Surface Casing OD / Shoe", $"{V(w.SurfaceCasingOdIn, "in")} @ {V(w.SurfaceCasingShoeFt, "ft MD")}"),
           ("Intermediate Casing OD / Shoe", $"{V(w.IntermediateCasingOdIn, "in")} @ {V(w.IntermediateCasingShoeFt, "ft MD")}"),
           ("Production Casing OD / ID", $"{V(w.ProdCasingOdIn, "in")} / {V(w.ProdCasingIdIn, "in")}"),
           ("Production Casing Grade & Weight", w.CasingGradeWeight),
           ("Production Casing Shoe / TOC", $"{V(w.CasingShoeFt, "ft MD")} / TOC {V(w.TopOfCementFt, "ft MD")}"),
           ("Production Tubing OD / ID", $"{V(w.TubingOdIn, "in")} / {V(w.TubingIdIn, "in")}"),
           ("Liner OD / Hanger Top", $"{V(w.LinerOdIn, "in")} / {V(w.LinerTopFt, "ft MD")}"),
           ("Tubing Landing Depth", V(w.TubingLandingFt, "ft MD")));

        var zRows = new List<string[]> { new[] { "Zone Name", "Interval (ft MD)", "Perforated Interval", "Packer Setting Depth" } };
        zRows.AddRange(w.Zones.Take(Math.Clamp(w.ZoneCount, 1, 4)).Select(z => new[]
        {
            z.Name,
            $"{V(z.TopFt)} – {V(z.BottomFt)} ft",
            z.PerfTopFt.HasValue ? $"{V(z.PerfTopFt)} – {V(z.PerfBottomFt)} ft" : "Uncased / N/A",
            V(z.PackerAboveFt, "ft MD")
        }));
        b.Add(new("T", "", zRows));

        b.Add(new("H1", "10. Perforation Design & Flow Efficiency"));
        KV("Perforation Parameter", "Design Value",
           ("Perforating Method", w.PerfMethod.ToString()),
           ("Shot Density", V(w.ShotsPerFoot, "spf")),
           ("Perforation Diameter", V(w.PerfDiameterIn, "in")),
           ("Formation Penetration", V(w.PenetrationIn, "in")),
           ("Gun Phasing", w.Phasing.ToString()));
        if (d.Efficiency is { IsValid: true } e)
        {
            KV("Flow Efficiency Metric", "Computed Result",
               ("Ideal Flow Rate (Q_ideal)", $"{e.IdealRateStbd:0.#} STB/D"),
               ("Actual Flow Rate (Q_actual)", $"{e.ActualRateStbd:0.#} STB/D"),
               ("Skin Components (Sfm / Spp / Sc_cor)", $"{e.Sfm:0.###} / {e.Spp:0.###} / {e.ScCorrected:0.###}"),
               ("Total Skin Factor (St)", $"{e.TotalSkin:0.###}"),
               ("Skin Pressure Drop (ΔP_skin)", $"{e.DeltaPSkinPsi:0.#} psi"),
               ("Flow Efficiency (FE)", $"{e.FlowEfficiencyFromPressure:0.###} — {e.Classification}"));
            b.Add(new("H2", "Step-by-Step Calculation Trace"));
            var trRows = new List<string[]> { new[] { "Step", "Governing Equation", "Substitution", "Result", "Source" } };
            trRows.AddRange(e.Trace.Select(t => new[] { t.Step, t.Equation, t.Substitution, t.Value?.ToString("0.####") ?? "", t.Source }));
            b.Add(new("T", "", trRows));
            foreach (var x in e.Warnings) b.Add(new("Note", x));
        }
        else b.Add(new("P", "No completion-efficiency calculation was run for this revision."));

        b.Add(new("H1", "11. Alternative Completion Comparison"));
        if (r.Alternatives.Count > 0)
        {
            var altRows = new List<string[]> { new[] { "Alternative Assembly", "Suitability", "Selected Components", "Warnings" } };
            altRows.AddRange(r.Alternatives.Select(a => new[] { a.Label, $"{a.Suitability}/100", string.Join("; ", a.OptionIds.Select(Name)), string.Join(" ", a.Warnings) }));
            b.Add(new("T", "", altRows));
        }
        else b.Add(new("P", "No alternative assemblies were ranked for this case."));

        b.Add(new("H1", "12. Risk Assessment & Data Gaps"));
        if (r.Missing.Count == 0 && r.Assumptions.Count == 0)
            b.Add(new("P", "All critical parameters were supplied for preliminary evaluation."));
        foreach (var m in r.Missing) b.Add(new("B", $"[{m.Severity}] {m.Message}"));
        foreach (var a in r.Assumptions) b.Add(new("B", "Assumption: " + a));
        foreach (var s in d.Explanation?.FurtherEvaluation ?? new()) b.Add(new("B", s));

        b.Add(new("H1", "13. Conclusion & Engineering Recommendations"));
        b.Add(new("P", r.StatusMessage));
        if (!string.IsNullOrWhiteSpace(w.EconomicNotes)) b.Add(new("B", "Economic note: " + w.EconomicNotes));
        if (!string.IsNullOrWhiteSpace(w.SafetyNotes)) b.Add(new("B", "Safety & well-control note: " + w.SafetyNotes));
        b.Add(new("Note", r.Disclaimer));

        b.Add(new("H1", "14. Technical References"));
        b.Add(new("B", ReportData.SourceTitle + " — pages cited per rule, Figures 1-1 through 1-43."));
        b.Add(new("B", "University of Kirkuk, College of Engineering, Department of Petroleum Engineering — Well Completion Intelligence (WCI) Studio."));
        return b;
    }
}
