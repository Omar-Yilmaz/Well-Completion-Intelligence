namespace WCI.Calculations;

/// <summary>Field-unit radial steady-state inputs (PDF p.39, p.47). k md, h ft, mu cp, Bo RB/STB, r ft, dP psi.</summary>
public sealed class FlowInput
{
    public double PermeabilityMd { get; set; }
    public double ThicknessFt { get; set; }
    public double ViscosityCp { get; set; }
    public double Bo { get; set; }
    public double DrainageRadiusFt { get; set; }
    public double WellboreRadiusFt { get; set; }
    /// <summary>Total (pe - pwf) in psi.</summary>
    public double DeltaPPsi { get; set; }
}

public enum ChartMode { Manual, Lookup }
public enum PerfPhasing { OneSide, Deg180, Deg120 }
public enum FlowEfficiencyClass { Impairment, ApproximatelyIdeal, Improvement }

public sealed class EfficiencyInput
{
    public FlowInput Flow { get; set; } = new();
    public double PerforatedThicknessFt { get; set; }

    // Sfm (Hawkins, PDF p.39-40). Provide override OR (kskin + rs). If none: Sfm = 0 and a warning is raised.
    public double? FormationSkinOverride { get; set; }
    public double? SkinZonePermeabilityMd { get; set; }
    public double? SkinZoneRadiusFt { get; set; }

    // Spp (Fig 1-40)
    public ChartMode SppMode { get; set; } = ChartMode.Manual;
    public double? SppChartValue { get; set; }

    // Sc (Fig 1-42 / 1-43)
    public ChartMode ScMode { get; set; } = ChartMode.Manual;
    public double? ScChartValue { get; set; }
    public double ShotsPerFoot { get; set; }
    public double PenetrationIn { get; set; }
    public PerfPhasing Phasing { get; set; } = PerfPhasing.OneSide;
    public double? PerforationDiameterIn { get; set; }
    public double? WellboreDiameterIn { get; set; }
}

public sealed record TraceStep(string Step, string Equation, string Substitution, double? Value, string Source, string Latex = "");

public sealed class EfficiencyResult
{
    public bool IsValid => Errors.Count == 0;
    public double IdealRateStbd { get; set; }
    public double ActualRateStbd { get; set; }
    public double Sfm { get; set; }
    public double Spp { get; set; }
    public double ScChart { get; set; }
    public double ScCorrected { get; set; }
    public double TotalSkin { get; set; }
    public double DeltaPSkinPsi { get; set; }
    /// <summary>FE = (dP - dPskin)/dP using the rate-consistent skin drop (PDF p.47 first form).</summary>
    public double FlowEfficiencyFromPressure { get; set; }
    /// <summary>FE = ln(re/rw) / (ln(re/rw) + St) (exact ratio Qactual/Qideal). Independent check.</summary>
    public double FlowEfficiencyFromLog { get; set; }
    public FlowEfficiencyClass Classification { get; set; }
    // Setters required so System.Text.Json round-trips saved calculation traces from SQLite
    public List<TraceStep> Trace { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}
