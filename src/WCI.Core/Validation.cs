namespace WCI.Core;

public enum IssueLevel { Error, Warning, Info }
public sealed record ValidationIssue(IssueLevel Level, string Stage, string Message);

public static class WellValidator
{
    public static List<ValidationIssue> Validate(WellInput w)
    {
        var l = new List<ValidationIssue>();
        void E(string s, string m) => l.Add(new(IssueLevel.Error, s, m));
        void W(string s, string m) => l.Add(new(IssueLevel.Warning, s, m));

        if (string.IsNullOrWhiteSpace(w.WellName)) E("1 Identification", "Well name is required.");
        if (w.MdFt is null) E("1 Identification", "Measured depth is required.");
        else if (w.MdFt <= 0) E("1 Identification", "Measured depth must be > 0 ft.");
        if (w.TvdFt is <= 0) E("1 Identification", "TVD must be > 0 ft.");
        if (w.TvdFt is not null && w.MdFt is not null && w.TvdFt > w.MdFt) E("1 Identification", "TVD cannot exceed MD.");
        if (w.Path == WellPath.Vertical && w.TvdFt is not null && w.MdFt is not null && Math.Abs(w.TvdFt.Value - w.MdFt.Value) > 1) W("1 Identification", "Vertical well but MD != TVD.");
        if (w.Lithology == Lithology.Unknown) W("2 Reservoir", "Lithology unknown.");
        if (w.PorosityPct is < 0 or > 100) E("2 Reservoir", "Porosity must be 0-100 %.");
        if (w.PermeabilityMd is <= 0) E("2 Reservoir", "Permeability must be > 0.");
        if (w.PayThicknessFt is <= 0) E("2 Reservoir", "Pay thickness must be > 0 ft.");
        if (w.ReservoirPressurePsi is <= 0) E("2 Reservoir", "Reservoir pressure must be > 0 psi.");
        if (w.OilViscosityCp is <= 0) E("2 Reservoir", "Oil viscosity must be > 0 cp.");
        if (w.Bo is <= 0) E("2 Reservoir", "Formation volume factor Bo must be > 0.");
        if (w.CompressiveStrengthPsi is null) W("2 Reservoir", "Compressive strength unknown (perforating method cannot be fully assessed).");
        if (w.Sand && w.Consolidation == Consolidation.Unknown) W("3 Challenges", "Sand production flagged but consolidation unknown.");
        if (w.ZoneCount is < 1 or > 4) E("4 Zones", "Zone count must be 1-4.");
        if (w.LiftType == LiftType.None && (w.ArtificialLift || w.LowPressure)) W("4 Zones", "Lift type 'None' conflicts with a low-pressure / artificial-lift flag.");
        if (w.ZoneCount == 1 && w.LiftRequiredInAllZones) W("4 Zones", "'Lift in all zones' set for a single-zone well.");

        // Telescopic casing checks
        if (w.SurfaceCasingOdIn is not null && w.IntermediateCasingOdIn is not null && w.IntermediateCasingOdIn >= w.SurfaceCasingOdIn)
            E("5 Geometry", "Intermediate casing OD must be smaller than surface casing OD.");
        if (w.IntermediateCasingOdIn is not null && w.ProdCasingOdIn is not null && w.ProdCasingOdIn >= w.IntermediateCasingOdIn)
            E("5 Geometry", "Production casing OD must be smaller than intermediate casing OD.");
        if (w.SurfaceCasingOdIn is not null && w.ProdCasingOdIn is not null && w.ProdCasingOdIn >= w.SurfaceCasingOdIn)
            E("5 Geometry", "Production casing OD must be smaller than surface casing OD.");
        if (w.SurfaceCasingShoeFt is not null && w.IntermediateCasingShoeFt is not null && w.SurfaceCasingShoeFt >= w.IntermediateCasingShoeFt)
            E("5 Geometry", "Surface casing shoe must be shallower than intermediate casing shoe.");
        if (w.IntermediateCasingShoeFt is not null && w.CasingShoeFt is not null && w.IntermediateCasingShoeFt >= w.CasingShoeFt)
            E("5 Geometry", "Intermediate casing shoe must be shallower than production casing shoe.");
        if (w.CasingShoeFt is not null && w.MdFt is not null && w.CasingShoeFt > w.MdFt)
            E("5 Geometry", "Production casing shoe cannot be deeper than measured depth.");
        if (w.TopOfCementFt is not null && w.CasingShoeFt is not null && w.TopOfCementFt > w.CasingShoeFt)
            E("5 Geometry", "Top of cement (TOC) cannot be deeper than production casing shoe.");

        if (w.ProdCasingIdIn is not null && w.TubingOdIn is not null)
        {
            int parallelStrings = w.ZoneCount >= 3 && w.SimultaneousProduction ? 3 : (w.ZoneCount == 2 && w.SimultaneousProduction ? 2 : 1);
            if (w.TubingOdIn >= w.ProdCasingIdIn) E("5 Geometry", "Tubing OD must be smaller than production-casing ID.");
            else if (parallelStrings >= 2 && parallelStrings * w.TubingOdIn >= w.ProdCasingIdIn)
                W("5 Geometry", $"{parallelStrings} parallel strings: {parallelStrings} x tubing OD >= casing ID (geometric check only; packer/coupling clearance not evaluated).");
        }
        if (w.ProdCasingIdIn is not null && w.ProdCasingOdIn is not null && w.ProdCasingIdIn >= w.ProdCasingOdIn) E("5 Geometry", "Casing ID must be smaller than OD.");
        if (w.TubingIdIn is not null && w.TubingOdIn is not null && w.TubingIdIn >= w.TubingOdIn) E("5 Geometry", "Tubing ID must be smaller than OD.");
        if (w.LinerOdIn is not null && w.ProdCasingIdIn is not null && w.LinerOdIn >= w.ProdCasingIdIn) E("5 Geometry", "Liner OD must be smaller than production-casing ID.");
        if (w.TubingLandingFt is not null && w.MdFt is not null && w.TubingLandingFt > w.MdFt) E("5 Geometry", "Tubing landing depth below TD.");

        var zs = w.Zones.Take(Math.Clamp(w.ZoneCount, 1, 4)).ToArray();
        for (int i = 0; i < zs.Length; i++)
        {
            var z = zs[i];
            if (z.TopFt is null || z.BottomFt is null) { W("5 Geometry", $"{z.Name}: top/bottom depths missing - schematic will be conceptual."); continue; }
            if (z.BottomFt <= z.TopFt) E("5 Geometry", $"{z.Name}: bottom must be below top.");
            if (w.MdFt is not null && z.BottomFt > w.MdFt) E("5 Geometry", $"{z.Name}: bottom below measured depth.");
            if (z.PerfTopFt is not null && z.PerfBottomFt is not null)
            {
                if (z.PerfTopFt < z.TopFt || z.PerfBottomFt > z.BottomFt) E("5 Geometry", $"{z.Name}: perforations outside zone.");
                if (z.PerfBottomFt <= z.PerfTopFt) E("5 Geometry", $"{z.Name}: perforation bottom must be below top.");
            }
            if (z.PackerAboveFt is not null && z.TopFt is not null && z.PackerAboveFt >= z.TopFt) E("5 Geometry", $"{z.Name}: packer must be above the zone top.");
            if (i > 0 && zs[i - 1].BottomFt is not null && z.TopFt < zs[i - 1].BottomFt) E("5 Geometry", $"{z.Name} overlaps {zs[i - 1].Name} (list zones shallow to deep).");
        }
        if (w.ShotsPerFoot is <= 0) E("6 Perforation", "Shots per foot must be > 0.");
        if (w.PerfDiameterIn is not null && Math.Abs(w.PerfDiameterIn.Value - 0.5) > 1e-6) W("6 Perforation", "Charts 1-42/1-43 assume 1/2 in perforations.");
        if (w.PerfMethod == PerfMethod.Bullet && w.ThroughTubing) E("6 Perforation", "Bullet guns cannot be run through tubing (PDF p.32).");
        if (w.PerfMethod == PerfMethod.Bullet && w.CompressiveStrengthPsi >= 6000) E("6 Perforation", "Bullet guns apply below ~6,000 psi compressive strength (PDF p.32).");
        if (w.DrainageRadiusFt is not null && w.WellboreRadiusFt is not null && w.DrainageRadiusFt <= w.WellboreRadiusFt) E("6 Perforation", "Drainage radius must exceed wellbore radius.");
        if (w.ReservoirPressurePsi is not null && w.BottomholePressurePsi is not null && w.BottomholePressurePsi >= w.ReservoirPressurePsi && w.Objective == WellObjective.Production)
            W("6 Perforation", "Bottomhole flowing pressure >= reservoir pressure (zero or negative drawdown for a producer).");
        if (w.TargetRateStbd is null) l.Add(new(IssueLevel.Info, "7 Operations", "No target rate given."));
        return l;
    }
}
