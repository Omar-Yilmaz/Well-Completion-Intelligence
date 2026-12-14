namespace WCI.Calculations;

public sealed record AuditRow(string Item, double Printed, double Computed, bool Agrees, string Comment);

/// <summary>PDF pp.48-49 worked example, independently recomputed. Chart readings (Spp 1.7, Sc 4.25) are taken from the PDF as printed.</summary>
public static class WorkedExample
{
    public static EfficiencyInput Input() => new()
    {
        Flow = new FlowInput { PermeabilityMd = 100, ThicknessFt = 25, ViscosityCp = 0.5, Bo = 1.4, DrainageRadiusFt = 660, WellboreRadiusFt = 0.375, DeltaPPsi = 1000 },
        PerforatedThicknessFt = 15,
        SppMode = ChartMode.Manual, SppChartValue = 1.7,
        ScMode = ChartMode.Manual, ScChartValue = 4.25,
        ShotsPerFoot = 4, PenetrationIn = 0, Phasing = PerfPhasing.OneSide,
        PerforationDiameterIn = 2   // example states 2 in; chart assumes 1/2 in -> warning expected
    };

    public static List<AuditRow> Audit()
    {
        var r = CompletionEfficiencyCalculator.Run(Input());
        AuditRow Row(string n, double printed, double calc, double tolRel, string why) =>
            new(n, printed, calc, Math.Abs(calc - printed) <= tolRel * Math.Abs(printed), why);
        return new()
        {
            Row("Q ideal (STB/D)", 3383.5, r.IdealRateStbd, 0.001, "Agrees."),
            Row("(Sc)cor = 4.25*25/15", 6.88, r.ScCorrected, 0.002, "Printed 6.88 is an arithmetic error; 4.25*25/15 = 7.083."),
            Row("St = Sfm+Sc+Spp", 8.58, r.TotalSkin, 0.002, "Propagated from the Sc error; correct St = 8.783."),
            Row("Q actual (STB/D)", 1555.4, r.ActualRateStbd, 0.001, "Printed Q corresponds to the CORRECT St (8.783), not the printed 8.58."),
            Row("dPskin (psi)", 528.74, r.DeltaPSkinPsi, 0.002, "Printed value inconsistent with both St values; correct = 540.1 psi."),
            Row("FE", 0.47, r.FlowEfficiencyFromPressure, 0.005, "Correct FE = 0.46 (cross-check ln(re/rw)/(ln(re/rw)+St) = 0.4597)."),
        };
    }
}
