namespace WCI.Calculations;

/// <summary>Pure equations from PDF pp.37-49. No UI, no I/O.</summary>
public static class SkinCalculator
{
    /// <summary>Darcy radial steady-state constant (PDF p.39).</summary>
    public const double DarcyConstant = 7.08e-3;
    /// <summary>Skin pressure-drop constant (PDF p.40). Note 1/141.2 = 7.082e-3, i.e. 0.03 % different from 7.08e-3.</summary>
    public const double SkinConstant = 141.2;
    /// <summary>Software convention (Derived): |FE-1| below this is "approximately ideal".</summary>
    public const double IdealTolerance = 0.02;

    public static double LnRatio(FlowInput f) => Math.Log(f.DrainageRadiusFt / f.WellboreRadiusFt);

    /// <summary>E1 - ideal rate, STB/D.</summary>
    public static double IdealRate(FlowInput f) =>
        DarcyConstant * f.PermeabilityMd * f.ThicknessFt * f.DeltaPPsi / (f.ViscosityCp * f.Bo * LnRatio(f));

    /// <summary>E6 - actual rate with total skin, STB/D.</summary>
    public static double ActualRate(FlowInput f, double totalSkin) =>
        DarcyConstant * f.PermeabilityMd * f.ThicknessFt * f.DeltaPPsi / (f.ViscosityCp * f.Bo * (LnRatio(f) + totalSkin));

    /// <summary>E3 - Hawkins formation skin: [(k-kskin)/kskin]*ln(rs/rw).</summary>
    public static double FormationSkin(double k, double kSkin, double rs, double rw)
    {
        if (kSkin <= 0) throw new ArgumentOutOfRangeException(nameof(kSkin), "Skin-zone permeability must be > 0.");
        if (rs <= rw) throw new ArgumentOutOfRangeException(nameof(rs), "Skin radius must exceed wellbore radius.");
        return (k - kSkin) / kSkin * Math.Log(rs / rw);
    }

    /// <summary>E5 - (Sc)cor = (Sc)chart * ht/hp.</summary>
    public static double CorrectedCompletionSkin(double scChart, double ht, double hp)
    {
        if (hp <= 0 || hp > ht) throw new ArgumentOutOfRangeException(nameof(hp), "Need 0 < hp <= ht.");
        return scChart * ht / hp;
    }

    /// <summary>E2 - skin pressure drop, psi.</summary>
    public static double SkinPressureDrop(double q, double mu, double bo, double k, double h, double skin) =>
        SkinConstant * q * mu * bo / (k * h) * skin;

    public static double FlowEfficiencyFromPressure(double dpTotal, double dpSkin) => (dpTotal - dpSkin) / dpTotal;

    public static double FlowEfficiencyFromLog(FlowInput f, double totalSkin)
    {
        double l = LnRatio(f);
        return l / (l + totalSkin);
    }

    public static FlowEfficiencyClass Classify(double fe) =>
        fe < 1 - IdealTolerance ? FlowEfficiencyClass.Impairment
        : fe > 1 + IdealTolerance ? FlowEfficiencyClass.Improvement
        : FlowEfficiencyClass.ApproximatelyIdeal;
}
