using System.Globalization;

namespace WCI.Core;

/// <summary>Turns wizard input into the fact dictionary the rules evaluate. null = unknown (rules never match unknowns).</summary>
public static class FactBuilder
{
    public static Dictionary<string, object?> Build(WellInput w, List<string>? assumptions = null)
    {
        var f = new Dictionary<string, object?>();
        string? EnumFact<T>(T v, T unknown) where T : struct, Enum => v.Equals(unknown) ? null : v.ToString().ToLowerInvariant();

        f["lithology"] = EnumFact(w.Lithology, Lithology.Unknown);
        f["consolidation"] = EnumFact(w.Consolidation, Consolidation.Unknown);
        f["sand"] = w.Sand;
        f["sandSeverity"] = EnumFact(w.SandSeverity, SandSeverity.Unknown);
        f["formationInstability"] = w.FormationInstability;
        f["formationDamage"] = w.FormationDamage;
        f["waterOrGas"] = w.ExcessWater || w.ExcessGas || w.WaterConing || w.GasConing;
        f["lowPressure"] = w.LowPressure;
        f["highRate"] = w.HighRate;
        f["corrosive"] = w.Corrosive;
        f["zonalIsolation"] = w.ZonalIsolation;
        f["selectiveStim"] = w.SelectiveStimulation;
        f["artificialLift"] = w.ArtificialLift || w.LiftType is LiftType.Pump or LiftType.GasLift;
        f["difficultWorkover"] = w.DifficultWorkover;
        f["zones"] = Math.Clamp(w.ZoneCount, 1, 4);
        f["simultaneous"] = w.SimultaneousProduction;
        f["independentMonitoring"] = w.IndependentMonitoring;
        f["zoneWorkover"] = w.ZoneSpecificWorkover;
        f["fluidsCompatible"] = w.FluidsCompatible;
        f["liftAllZones"] = w.LiftRequiredInAllZones;
        f["isolationMandatory"] = w.IsolationMandatory;
        f["liftType"] = w.LiftType.ToString().ToLowerInvariant();
        f["gasLiftSupplyAvailable"] = w.GasLiftSupplyAvailable;
        f["safetyShutIn"] = w.SafetyShutInRequired;
        f["compressiveStrength"] = w.CompressiveStrengthPsi;
        f["throughTubing"] = w.ThroughTubing;
        f["objective"] = w.Objective.ToString().ToLowerInvariant();

        if (w.LiftType == LiftType.Undecided && (w.ArtificialLift || w.LowPressure))
            assumptions?.Add("Artificial-lift type is undecided: lift-type exclusions are not applied.");
        if (w.ZoneCount < 1 || w.ZoneCount > 4) assumptions?.Add("Zone count outside 1-4 was clamped.");
        return f;
    }

    public static bool Matches(Condition c, IReadOnlyDictionary<string, object?> facts)
    {
        if (!facts.TryGetValue(c.Fact, out var v) || v is null) return false;
        switch (v)
        {
            case bool b:
                bool.TryParse(c.Value, out var cb);
                return c.Op switch { Op.Eq => b == cb, Op.Ne => b != cb, _ => false };
            case int or double or float or long:
                double d = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                if (!double.TryParse(c.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var cd)) return false;
                return c.Op switch { Op.Eq => Math.Abs(d - cd) < 1e-9, Op.Ne => Math.Abs(d - cd) >= 1e-9, Op.Gt => d > cd, Op.Ge => d >= cd, Op.Lt => d < cd, Op.Le => d <= cd, _ => false };
            default:
                string s = Convert.ToString(v, CultureInfo.InvariantCulture)!.ToLowerInvariant();
                return c.Op switch { Op.Eq => s == c.Value, Op.Ne => s != c.Value, _ => false };
        }
    }
}
