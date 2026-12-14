using System.Globalization;
using System.Text;

namespace WCI.Calculations;

public static class CompletionEfficiencyCalculator
{
    private static string F(double v) => v.ToString("G6", CultureInfo.InvariantCulture);

    public static EfficiencyResult Run(EfficiencyInput i, ChartRegistry? charts = null)
    {
        var r = new EfficiencyResult();
        var f = i.Flow;

        // ---- validation ----
        void Pos(double v, string n) { if (!(v > 0) || !double.IsFinite(v)) r.Errors.Add($"{n} must be a finite number > 0."); }
        Pos(f.PermeabilityMd, "Permeability"); Pos(f.ThicknessFt, "Thickness"); Pos(f.ViscosityCp, "Viscosity");
        Pos(f.Bo, "Bo"); Pos(f.DrainageRadiusFt, "Drainage radius"); Pos(f.WellboreRadiusFt, "Wellbore radius"); Pos(f.DeltaPPsi, "Total pressure drop");
        Pos(i.PerforatedThicknessFt, "Perforated thickness");
        if (f.DrainageRadiusFt <= f.WellboreRadiusFt) r.Errors.Add("Drainage radius must exceed wellbore radius.");
        if (i.PerforatedThicknessFt > f.ThicknessFt) r.Errors.Add("Perforated thickness cannot exceed formation thickness.");
        if (i.SkinZoneRadiusFt.HasValue && i.SkinZoneRadiusFt.Value >= f.DrainageRadiusFt)
            r.Errors.Add($"Damaged-zone radius rs ({F(i.SkinZoneRadiusFt.Value)} ft) must be smaller than drainage radius re ({F(f.DrainageRadiusFt)} ft).");
        if (r.Errors.Count > 0) return r;

        // ---- physical plausibility guardrails (non-blocking warnings for likely typos / out-of-envelope inputs) ----
        if (f.Bo < 0.95 || f.Bo > 3.5)
            r.Warnings.Add($"Plausibility check: Bo = {F(f.Bo)} RB/STB is outside typical crude-oil range (1.0–2.5 RB/STB).");
        if (f.PermeabilityMd < 0.01 || f.PermeabilityMd > 20000)
            r.Warnings.Add($"Plausibility check: k = {F(f.PermeabilityMd)} md is outside typical conventional Darcy flow range (0.01–20,000 md).");
        if (f.ViscosityCp < 0.05 || f.ViscosityCp > 1000)
            r.Warnings.Add($"Plausibility check: viscosity μ = {F(f.ViscosityCp)} cp is outside typical oil range (0.1–500 cp).");
        if (f.DeltaPPsi > 10000)
            r.Warnings.Add($"Plausibility check: drawdown ΔP = {F(f.DeltaPPsi)} psi is unusually large — verify Pe − Pwf.");
        if (i.SkinZoneRadiusFt.HasValue && i.SkinZoneRadiusFt.Value > 50)
            r.Warnings.Add($"Plausibility check: skin radius rs = {F(i.SkinZoneRadiusFt.Value)} ft is unusually deep for near-wellbore mud invasion.");
        if (i.WellboreDiameterIn.HasValue && Math.Abs(24.0 * f.WellboreRadiusFt - i.WellboreDiameterIn.Value) > 0.35)
            r.Warnings.Add($"Geometry mismatch: rw = {F(f.WellboreRadiusFt)} ft implies {F(24.0 * f.WellboreRadiusFt)} in wellbore diameter, but Wellbore dia. input is {F(i.WellboreDiameterIn.Value)} in.");
        if (i.SppMode == ChartMode.Manual && i.SppChartValue.HasValue && i.SppChartValue.Value < 0)
            r.Warnings.Add($"Plausibility check: partial-penetration skin Spp = {F(i.SppChartValue.Value)} is negative (physically Spp ≥ 0).");
        if (i.ShotsPerFoot > 24 || i.PenetrationIn > 60)
            r.Warnings.Add($"Plausibility check: perforation density ({F(i.ShotsPerFoot)} spf) or penetration ({F(i.PenetrationIn)} in) exceeds typical shaped-charge gun limits.");

        double ht = f.ThicknessFt, hp = i.PerforatedThicknessFt, rw = f.WellboreRadiusFt;
        double ln = SkinCalculator.LnRatio(f);

        // ---- ideal rate ----
        r.IdealRateStbd = SkinCalculator.IdealRate(f);
        r.Trace.Add(new("Ideal rate",
            "Q_ideal = 0.00708 · k · h · ΔP / [μ · Bₒ · ln(rₑ / r_w)]",
            $"0.00708 × {F(f.PermeabilityMd)} × {F(ht)} × {F(f.DeltaPPsi)} / ({F(f.ViscosityCp)} × {F(f.Bo)} × {F(ln)})",
            r.IdealRateStbd, "PDF p.47 (E1)",
            $@"Q_{{\text{{ideal}}}} = \frac{{0.00708\,k\,h\,\Delta P}}{{\mu\,B_o\,\ln(r_e/r_w)}} = \frac{{0.00708({F(f.PermeabilityMd)})({F(ht)})({F(f.DeltaPPsi)})}}{{({F(f.ViscosityCp)})({F(f.Bo)})({F(ln)})}} = {r.IdealRateStbd:0.##}\;\text{{STB/D}}"));

        // ---- Sfm ----
        if (i.FormationSkinOverride.HasValue)
        {
            r.Sfm = i.FormationSkinOverride.Value;
            r.Trace.Add(new("Formation skin S_fm", "User-supplied override", F(r.Sfm), r.Sfm, "User",
                $@"S_{{fm}} = {F(r.Sfm)}\;\text{{(user supplied)}}"));
        }
        else if (i.SkinZonePermeabilityMd.HasValue && i.SkinZoneRadiusFt.HasValue)
        {
            try { r.Sfm = SkinCalculator.FormationSkin(f.PermeabilityMd, i.SkinZonePermeabilityMd.Value, i.SkinZoneRadiusFt.Value, rw); }
            catch (ArgumentOutOfRangeException ex) { r.Errors.Add(ex.Message); return r; }
            r.Trace.Add(new("Formation skin S_fm",
                "S_fm = [(k − k_s) / k_s] · ln(r_s / r_w)",
                $"(({F(f.PermeabilityMd)} − {F(i.SkinZonePermeabilityMd.Value)}) / {F(i.SkinZonePermeabilityMd.Value)}) · ln({F(i.SkinZoneRadiusFt.Value)} / {F(rw)})",
                r.Sfm, "PDF p.40 (E3, Hawkins)",
                $@"S_{{fm}} = \left(\frac{{k - k_s}}{{k_s}}\right)\ln\!\left(\frac{{r_s}}{{r_w}}\right) = \left(\frac{{{F(f.PermeabilityMd)} - {F(i.SkinZonePermeabilityMd.Value)}}}{{{F(i.SkinZonePermeabilityMd.Value)}}}\right)\ln\!\left(\frac{{{F(i.SkinZoneRadiusFt.Value)}}}{{{F(rw)}}}\right) = {r.Sfm:0.###}"));
        }
        else
        {
            r.Sfm = 0;
            r.Warnings.Add("No formation-skin data: Sfm assumed 0 (as in the PDF example). Damage/stimulation is NOT represented.");
            r.Trace.Add(new("Formation skin S_fm", "No damage data (assumed 0)", "0", 0, "Assumption",
                @"S_{fm} = 0\;\text{(assumed; no damage data)}"));
        }

        // ---- Spp ----
        double sppChart;
        if (hp >= ht)
        {
            // Fully penetrating interval (b = 1) has zero partial-penetration skin regardless of chart entry
            sppChart = 0;
            r.Spp = 0;
            r.Warnings.Add("Fully penetrating interval: Spp set to 0 (b = 1).");
        }
        else if (i.SppMode == ChartMode.Lookup)
        {
            var ds = charts?.Get(ChartRegistry.Fig140);
            double b = hp / ht, key = ht / rw;
            var rd = ds?.Lookup(key, b) ?? new ChartReading(null, ChartStatus.DatasetNotLoaded, "Chart registry missing.", 0);
            if (rd.Value == null) { r.Errors.Add("Spp lookup failed: " + rd.Message); return r; }
            sppChart = rd.Value.Value;
            r.Spp = sppChart;
            r.Warnings.Add($"Spp from chart lookup (b={F(b)}, ht/rw={F(key)}): {rd.Message} +/-{F(rd.Uncertainty)}");
        }
        else if (i.SppChartValue.HasValue)
        {
            sppChart = i.SppChartValue.Value;
            r.Spp = sppChart;
        }
        else
        {
            r.Errors.Add("Spp: enter the Fig 1-40 reading (manual mode) or load the chart dataset.");
            return r;
        }
        r.Trace.Add(new("Partial penetration S_pp",
            "S_pp = f(b = h_p / h_t, h_t / r_w)",
            $"b = {F(hp / ht)}, h_t / r_w = {F(ht / rw)} → {F(sppChart)}",
            r.Spp, "PDF p.41, Fig 1-40",
            $@"S_{{pp}} = f\!\left(b = \frac{{{F(hp)}}}{{{F(ht)}}} = {F(hp / ht)},\; \frac{{h_t}}{{r_w}} = {F(ht / rw)}\right) = {r.Spp:0.###}"));
        r.Warnings.Add("PDF text (p.41) says Spp depends on hp/rw but the worked example and chart label use ht/rw; this software uses ht/rw.");

        // ---- Sc ----
        double scChart;
        if (i.ScMode == ChartMode.Lookup)
        {
            string id = i.Phasing == PerfPhasing.OneSide ? ChartRegistry.Fig142 : ChartRegistry.Fig143;
            var rd = charts?.Get(id)?.Lookup(i.ShotsPerFoot, i.PenetrationIn) ?? new ChartReading(null, ChartStatus.DatasetNotLoaded, "Chart registry missing.", 0);
            if (rd.Value == null) { r.Errors.Add("Sc lookup failed: " + rd.Message); return r; }
            scChart = rd.Value.Value;
            r.Warnings.Add($"Sc from {id} ({F(i.ShotsPerFoot)} spf, {F(i.PenetrationIn)} in): {rd.Message} +/-{F(rd.Uncertainty)}");
        }
        else if (i.ScChartValue.HasValue) scChart = i.ScChartValue.Value;
        else { r.Errors.Add("Sc: enter the Fig 1-42/1-43 reading (manual mode) or load the chart dataset."); return r; }
        if (i.Phasing == PerfPhasing.Deg120) r.Warnings.Add("120 deg phasing: PDF Fig 1-43 note says its chart 'may be used' for spiral 120 deg.");
        if (i.PerforationDiameterIn.HasValue && Math.Abs(i.PerforationDiameterIn.Value - 0.5) > 1e-6)
            r.Warnings.Add($"Charts 1-42/1-43 assume 1/2 in perforations; input is {F(i.PerforationDiameterIn.Value)} in. Chart reading is outside its stated assumptions.");
        if (i.WellboreDiameterIn.HasValue && Math.Abs(i.WellboreDiameterIn.Value - 9.875) > 1e-6)
            r.Warnings.Add($"Charts 1-42/1-43 assume 9 7/8 in wellbore; input is {F(i.WellboreDiameterIn.Value)} in.");
        r.ScChart = scChart;
        r.ScCorrected = SkinCalculator.CorrectedCompletionSkin(scChart, ht, hp);
        r.Trace.Add(new("Completion skin (S_c)cor",
            "(S_c)cor = (S_c)chart · (h_t / h_p)",
            $"{F(scChart)} × ({F(ht)} / {F(hp)})",
            r.ScCorrected, "PDF p.41 (E5)",
            $@"(S_c)_{{\text{{cor}}}} = (S_c)_{{\text{{chart}}}}\,\frac{{h_t}}{{h_p}} = {F(scChart)}\times\frac{{{F(ht)}}}{{{F(hp)}}} = {r.ScCorrected:0.###}"));

        // ---- total ----
        r.TotalSkin = r.Sfm + r.ScCorrected + r.Spp;
        r.Trace.Add(new("Total skin S_t",
            "S_t = S_fm + (S_c)cor + S_pp",
            $"{F(r.Sfm)} + {F(r.ScCorrected)} + {F(r.Spp)}",
            r.TotalSkin, "PDF p.38 (E4)",
            $@"S_t = S_{{fm}} + (S_c)_{{\text{{cor}}}} + S_{{pp}} = {F(r.Sfm)} + {F(r.ScCorrected)} + {F(r.Spp)} = {r.TotalSkin:0.###}"));
        if (ln + r.TotalSkin <= 0) { r.Errors.Add("ln(re/rw) + St <= 0: physically invalid (very large negative skin)."); return r; }

        r.ActualRateStbd = SkinCalculator.ActualRate(f, r.TotalSkin);
        r.Trace.Add(new("Actual rate Q_actual",
            "Q_actual = 0.00708 · k · h · ΔP / [μ · Bₒ · (ln(rₑ / r_w) + S_t)]",
            $"0.00708 × {F(f.PermeabilityMd)} × {F(ht)} × {F(f.DeltaPPsi)} / ({F(f.ViscosityCp)} × {F(f.Bo)} × ({F(ln)} + {F(r.TotalSkin)}))",
            r.ActualRateStbd, "PDF p.47 (E6)",
            $@"Q_{{\text{{actual}}}} = \frac{{0.00708\,k\,h\,\Delta P}}{{\mu\,B_o\,\left[\ln(r_e/r_w) + S_t\right]}} = \frac{{0.00708({F(f.PermeabilityMd)})({F(ht)})({F(f.DeltaPPsi)})}}{{({F(f.ViscosityCp)})({F(f.Bo)})({F(ln)} + {F(r.TotalSkin)})}} = {r.ActualRateStbd:0.##}\;\text{{STB/D}}"));

        r.DeltaPSkinPsi = SkinCalculator.SkinPressureDrop(r.ActualRateStbd, f.ViscosityCp, f.Bo, f.PermeabilityMd, ht, r.TotalSkin);
        r.Trace.Add(new("Skin pressure drop ΔP_skin",
            "ΔP_skin = 141.2 · Q · μ · Bₒ · S_t / (k · h)",
            $"141.2 × {F(r.ActualRateStbd)} × {F(f.ViscosityCp)} × {F(f.Bo)} × {F(r.TotalSkin)} / ({F(f.PermeabilityMd)} × {F(ht)})",
            r.DeltaPSkinPsi, "PDF p.42 (E2)",
            $@"\Delta P_{{\text{{skin}}}} = \frac{{141.2\,Q\,\mu\,B_o\,S_t}}{{k\,h}} = \frac{{141.2({F(r.ActualRateStbd)})({F(f.ViscosityCp)})({F(f.Bo)})({F(r.TotalSkin)})}}{{({F(f.PermeabilityMd)})({F(ht)})}} = {r.DeltaPSkinPsi:0.##}\;\text{{psi}}"));

        r.FlowEfficiencyFromPressure = SkinCalculator.FlowEfficiencyFromPressure(f.DeltaPPsi, r.DeltaPSkinPsi);
        r.FlowEfficiencyFromLog = SkinCalculator.FlowEfficiencyFromLog(f, r.TotalSkin);
        r.Trace.Add(new("Flow efficiency FE",
            "FE = (ΔP − ΔP_skin) / ΔP",
            $"({F(f.DeltaPPsi)} − {F(r.DeltaPSkinPsi)}) / {F(f.DeltaPPsi)}",
            r.FlowEfficiencyFromPressure, "PDF p.47",
            $@"FE = \frac{{\Delta P - \Delta P_{{\text{{skin}}}}}}{{\Delta P}} = \frac{{{F(f.DeltaPPsi)} - {F(r.DeltaPSkinPsi)}}}{{{F(f.DeltaPPsi)}}} = {r.FlowEfficiencyFromPressure:0.###}"));
        r.Trace.Add(new("FE cross-check",
            "FE = ln(rₑ / r_w) / [ln(rₑ / r_w) + S_t]",
            $"{F(ln)} / ({F(ln)} + {F(r.TotalSkin)})",
            r.FlowEfficiencyFromLog, "Derived (independent check)",
            $@"FE_{{\text{{log}}}} = \frac{{\ln(r_e/r_w)}}{{\ln(r_e/r_w) + S_t}} = \frac{{{F(ln)}}}{{{F(ln)} + {F(r.TotalSkin)}}} = {r.FlowEfficiencyFromLog:0.###}"));
        if (Math.Abs(r.FlowEfficiencyFromPressure - r.FlowEfficiencyFromLog) > 0.002)
            r.Warnings.Add("FE forms differ by >0.002 (the constants 7.08e-3 and 141.2 are not exact reciprocals).");
        r.Classification = SkinCalculator.Classify(r.FlowEfficiencyFromLog);
        return r;
    }

    /// <summary>Builds a copy-paste-ready LaTeX equation block for all computed steps.</summary>
    public static string ToLatexBlock(EfficiencyResult r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("% Well Completion Efficiency Equations (Generated by WCI — University of Kirkuk)");
        int idx = 1;
        foreach (var step in r.Trace.Where(t => !string.IsNullOrWhiteSpace(t.Latex)))
        {
            sb.AppendLine($"% ({idx++}) {step.Step} [{step.Source}]");
            sb.AppendLine(@"\begin{equation}");
            sb.AppendLine("  " + step.Latex);
            sb.AppendLine(@"\end{equation}");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /// <summary>Sensitivity of rate and FE to total skin (table for the UI).</summary>
    public static IEnumerable<(double St, double Q, double FE)> SkinSweep(FlowInput f, double from, double to, double step)
    {
        double l = SkinCalculator.LnRatio(f);
        for (double s = from; s <= to + 1e-9; s += step)
            if (l + s > 0) yield return (s, SkinCalculator.ActualRate(f, s), l / (l + s));
    }
}
