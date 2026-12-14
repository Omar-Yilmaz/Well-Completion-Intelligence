using CommunityToolkit.Mvvm.ComponentModel;

namespace WCI.Core;

public enum WellObjective { Production, Injection, Observation, Other }
public enum FluidType { Oil, Gas }
public enum WellPath { Vertical, Deviated, Horizontal }
public enum Lithology { Unknown, Sandstone, Carbonate, Other }
public enum Consolidation { Unknown, Consolidated, Unconsolidated }
public enum DriveMechanism { Unknown, DissolvedGas, GasCap, Water, SecondaryRecovery }
public enum SandSeverity { Unknown, Minor, Moderate, Severe }
public enum LiftType { Undecided, None, Pump, GasLift }
public enum PerfMethod { Unspecified, Bullet, Jet, Hydraulic }
public enum PhasingKind { OneSide, Deg180, Deg120 }

public partial class ZoneInput : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private double? _topFt;
    [ObservableProperty] private double? _bottomFt;
    [ObservableProperty] private double? _perfTopFt;
    [ObservableProperty] private double? _perfBottomFt;
    [ObservableProperty] private double? _packerAboveFt;
}

/// <summary>All wizard data (stages 1-7). Optional numbers are nullable: null = unknown, never silently defaulted.</summary>
public partial class WellInput : ObservableObject
{
    // Stage 1
    [ObservableProperty] private string _wellName = "";
    [ObservableProperty] private string _field = "";
    [ObservableProperty] private string _reservoir = "";
    [ObservableProperty] private string _engineer = "";
    [ObservableProperty] private string _projectName = "";
    [ObservableProperty] private WellObjective _objective = WellObjective.Production;
    [ObservableProperty] private FluidType _fluid = FluidType.Oil;
    [ObservableProperty] private bool _isRecompletion;
    [ObservableProperty] private WellPath _path = WellPath.Vertical;
    [ObservableProperty] private double? _mdFt;
    [ObservableProperty] private double? _tvdFt;

    // Stage 2
    [ObservableProperty] private Lithology _lithology = Lithology.Unknown;
    [ObservableProperty] private Consolidation _consolidation = Consolidation.Unknown;
    [ObservableProperty] private double? _porosityPct;
    [ObservableProperty] private double? _permeabilityMd;
    [ObservableProperty] private double? _reservoirPressurePsi;
    [ObservableProperty] private double? _temperatureF;
    [ObservableProperty] private double? _payThicknessFt;
    [ObservableProperty] private double? _compressiveStrengthPsi;
    [ObservableProperty] private double? _oilViscosityCp;
    [ObservableProperty] private double? _bo;
    [ObservableProperty] private DriveMechanism _drive = DriveMechanism.Unknown;

    // Stage 3 - challenges (multi-select)
    [ObservableProperty] private bool _sand;
    [ObservableProperty] private bool _formationInstability;
    [ObservableProperty] private bool _formationDamage;
    [ObservableProperty] private bool _excessWater;
    [ObservableProperty] private bool _excessGas;
    [ObservableProperty] private bool _waterConing;
    [ObservableProperty] private bool _gasConing;
    [ObservableProperty] private bool _lowPressure;
    [ObservableProperty] private bool _highRate;
    [ObservableProperty] private bool _corrosive;
    [ObservableProperty] private bool _zonalIsolation;
    [ObservableProperty] private bool _selectiveStimulation;
    [ObservableProperty] private bool _artificialLift;
    [ObservableProperty] private bool _difficultWorkover;
    // sand follow-ups
    [ObservableProperty] private SandSeverity _sandSeverity = SandSeverity.Unknown;
    [ObservableProperty] private bool _sandMeasured;
    [ObservableProperty] private bool _sieveDataAvailable;
    [ObservableProperty] private string _existingCasingConfig = "";

    // Stage 4
    [ObservableProperty] private int _zoneCount = 1;
    [ObservableProperty] private bool _simultaneousProduction = true;
    [ObservableProperty] private bool _independentMonitoring;
    [ObservableProperty] private bool _zoneSpecificWorkover;
    [ObservableProperty] private bool _fluidsCompatible = true;
    [ObservableProperty] private bool _liftRequiredInAllZones;
    [ObservableProperty] private bool _isolationMandatory;
    [ObservableProperty] private LiftType _liftType = LiftType.Undecided;
    [ObservableProperty] private bool? _gasLiftSupplyAvailable;
    [ObservableProperty] private bool _safetyShutInRequired;

    // Stage 5 - Casing Program & Wellbore Geometry
    [ObservableProperty] private double? _surfaceCasingOdIn;
    [ObservableProperty] private double? _surfaceCasingShoeFt;
    [ObservableProperty] private double? _intermediateCasingOdIn;
    [ObservableProperty] private double? _intermediateCasingShoeFt;
    [ObservableProperty] private double? _prodCasingOdIn;
    [ObservableProperty] private double? _prodCasingIdIn;
    [ObservableProperty] private double? _casingShoeFt;
    [ObservableProperty] private double? _topOfCementFt;
    [ObservableProperty] private string _casingGradeWeight = "";
    [ObservableProperty] private double? _tubingOdIn;
    [ObservableProperty] private double? _tubingIdIn;
    [ObservableProperty] private double? _linerOdIn;
    [ObservableProperty] private double? _linerTopFt;
    [ObservableProperty] private double? _openHoleDiameterIn;
    [ObservableProperty] private double? _tubingLandingFt;
    /// <summary>Index 0 = shallowest zone. Only the first ZoneCount entries are used.</summary>
    public ZoneInput[] Zones { get; set; } = Enumerable.Range(1, 4).Select(i => new ZoneInput { Name = $"Zone {i}" }).ToArray();

    // Stage 6
    [ObservableProperty] private PerfMethod _perfMethod = PerfMethod.Unspecified;
    [ObservableProperty] private bool _throughTubing;
    [ObservableProperty] private double? _shotsPerFoot;
    [ObservableProperty] private double? _perfDiameterIn;
    [ObservableProperty] private double? _penetrationIn;
    [ObservableProperty] private PhasingKind _phasing = PhasingKind.OneSide;
    [ObservableProperty] private double? _drainageRadiusFt;
    [ObservableProperty] private double? _wellboreRadiusFt;
    [ObservableProperty] private double? _bottomholePressurePsi;
    [ObservableProperty] private double? _skinZonePermeabilityMd;
    [ObservableProperty] private double? _skinZoneRadiusFt;

    // Stage 7
    [ObservableProperty] private double? _targetRateStbd;
    [ObservableProperty] private double? _expectedLifeYears;
    [ObservableProperty] private string _economicNotes = "";
    [ObservableProperty] private string _safetyNotes = "";
}
