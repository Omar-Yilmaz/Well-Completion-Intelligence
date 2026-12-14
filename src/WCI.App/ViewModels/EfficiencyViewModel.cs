using System.IO;
using System.Text;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using WCI.App.Services;
using WCI.App.Views;
using WCI.Calculations;
using WCI.Core;

namespace WCI.App.ViewModels;

public sealed record SweepRow(string St, string Q, string FE);
public sealed record AuditView(string Item, string Printed, string Computed, string Verdict, string Comment);
public sealed record RenderedEquation(string Number, string Step, string Source, string Formula);

public sealed partial class EfficiencyViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    public ObservableCollection<TraceStep> Trace { get; } = new();
    public ObservableCollection<RenderedEquation> RenderedEquations { get; } = new();
    public ObservableCollection<string> Messages { get; } = new();
    public ObservableCollection<AuditView> Audit { get; } = new();
    public ObservableCollection<SweepRow> Sweep { get; } = new();

    [ObservableProperty] private double _k = 100, _h = 25, _mu = 0.5, _bo = 1.4, _re = 660, _rw = 0.375, _deltaP = 1000, _hp = 15;
    [ObservableProperty] private double? _sppManual, _scManual, _perfDiaIn, _wbDiaIn, _kSkin, _rs, _sfmOverride;
    [ObservableProperty] private double _spf = 4, _penetration;
    [ObservableProperty] private bool _lookupSpp, _lookupSc;
    [ObservableProperty] private PerfPhasing _phasing = PerfPhasing.OneSide;
    [ObservableProperty] private string _summary = "Enter data (or load a Ready Case / worked example) and press Calculate.";
    [ObservableProperty] private string _chartStatus = "";
    [ObservableProperty] private string _latexEquations = "% Press Calculate to generate LaTeX equations.";
    [ObservableProperty] private bool _showRawLatex;

    // v3.5 Structured KPI & 3-Chart Telemetry Bindings
    [ObservableProperty] private bool _hasResult;
    [ObservableProperty] private double _idealQ, _actualQ, _stimulatedQ, _reservoirP = 2500, _effectiveRs = 4.0;
    [ObservableProperty] private double _sfmVal, _scCorVal, _sppVal, _totalSkinVal, _deltaPSkinVal, _flowEfficiencyVal;
    [ObservableProperty] private string _rateKpi = "-", _rateSub = "Ideal: -";
    [ObservableProperty] private string _skinKpi = "-", _skinSub = "Sfm / Sc(cor) / Spp";
    [ObservableProperty] private string _dpSkinKpi = "-", _dpSkinSub = "of total drawdown";
    [ObservableProperty] private string _feKpi = "-", _feClassification = "Not calculated";
    [ObservableProperty] private string _upliftInsight = "Run a calculation to see stimulation uplift potential.";
    [ObservableProperty] private IReadOnlyList<SkinSweepPoint> _sweepPoints = Array.Empty<SkinSweepPoint>();

    // Plot Switcher: 0 = Skin Sensitivity, 1 = Radial Pressure Funnel, 2 = IPR Drawdown Curve
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSensitivityPlot))]
    [NotifyPropertyChangedFor(nameof(IsPressurePlot))]
    [NotifyPropertyChangedFor(nameof(IsIprPlot))]
    private int _activePlotIndex;

    public bool IsSensitivityPlot => ActivePlotIndex == 0;
    public bool IsPressurePlot => ActivePlotIndex == 1;
    public bool IsIprPlot => ActivePlotIndex == 2;

    // Live What-If Sliders
    private bool _syncingWhatIf;
    [ObservableProperty] private double _whatIfSfm;
    [ObservableProperty] private double _whatIfHp = 15;
    [ObservableProperty] private double _whatIfSc = 4.25;
    [ObservableProperty] private double _whatIfMaxHp = 25;

    public EfficiencyViewModel(ProjectSession s)
    {
        Session = s;
        UpdateChartStatus();
        s.CaseLoaded += OnCaseLoaded;
        if (s.ActiveCase != null) OnCaseLoaded(s.ActiveCase);
    }

    [RelayCommand]
    private void SelectPlot(string? indexStr)
    {
        if (int.TryParse(indexStr, out int idx) && idx is >= 0 and <= 2)
            ActivePlotIndex = idx;
    }

    private void OnCaseLoaded(ReadyCase rc)
    {
        var effIn = rc.CreateEfficiency?.Invoke();
        if (effIn != null)
        {
            ApplyInput(effIn);
            Calculate();
            if (rc.Id == "ch2-worked-example") RunAudit();
        }
        else
        {
            FillFromWizard();
        }
    }

    private void ApplyInput(EfficiencyInput e)
    {
        var f = e.Flow;
        K = f.PermeabilityMd; H = f.ThicknessFt; Mu = f.ViscosityCp; Bo = f.Bo;
        Re = f.DrainageRadiusFt; Rw = f.WellboreRadiusFt; DeltaP = f.DeltaPPsi; Hp = e.PerforatedThicknessFt;
        SfmOverride = e.FormationSkinOverride; KSkin = e.SkinZonePermeabilityMd; Rs = e.SkinZoneRadiusFt;
        LookupSpp = e.SppMode == ChartMode.Lookup; SppManual = e.SppChartValue;
        LookupSc = e.ScMode == ChartMode.Lookup; ScManual = e.ScChartValue;
        Spf = e.ShotsPerFoot; Penetration = e.PenetrationIn; Phasing = e.Phasing;
        PerfDiaIn = e.PerforationDiameterIn; WbDiaIn = e.WellboreDiameterIn;
        SyncSlidersFromInputs();
    }

    private void SyncSlidersFromInputs()
    {
        _syncingWhatIf = true;
        WhatIfMaxHp = Math.Max(5, H);
        WhatIfHp = Math.Clamp(Hp, 1, WhatIfMaxHp);
        WhatIfSfm = Math.Clamp(SfmOverride ?? SfmVal, -3, 15);
        WhatIfSc = Math.Clamp(ScManual ?? 0, 0, 12);
        _syncingWhatIf = false;
    }

    partial void OnWhatIfSfmChanged(double value)
    {
        if (_syncingWhatIf) return;
        SfmOverride = Math.Round(value, 2);
        CalculateCore(syncSliders: false);
    }

    partial void OnWhatIfHpChanged(double value)
    {
        if (_syncingWhatIf) return;
        Hp = Math.Round(Math.Clamp(value, 1, Math.Max(1, H)), 1);
        CalculateCore(syncSliders: false);
    }

    partial void OnWhatIfScChanged(double value)
    {
        if (_syncingWhatIf) return;
        LookupSc = false;
        ScManual = Math.Round(value, 2);
        CalculateCore(syncSliders: false);
    }

    private void UpdateChartStatus() =>
        ChartStatus = string.Join("  |  ", Session.Charts.All.Select(c => $"{c.Id}: {(c.HasData ? (c.Verified ? "loaded, verified" : "loaded, UNVERIFIED") : "no data (manual entry)")}"));

    private EfficiencyInput Build() => new()
    {
        Flow = new FlowInput { PermeabilityMd = K, ThicknessFt = H, ViscosityCp = Mu, Bo = Bo, DrainageRadiusFt = Re, WellboreRadiusFt = Rw, DeltaPPsi = DeltaP },
        PerforatedThicknessFt = Hp, FormationSkinOverride = SfmOverride, SkinZonePermeabilityMd = KSkin, SkinZoneRadiusFt = Rs,
        SppMode = LookupSpp ? ChartMode.Lookup : ChartMode.Manual, SppChartValue = SppManual,
        ScMode = LookupSc ? ChartMode.Lookup : ChartMode.Manual, ScChartValue = ScManual,
        ShotsPerFoot = Spf, PenetrationIn = Penetration, Phasing = Phasing, PerforationDiameterIn = PerfDiaIn, WellboreDiameterIn = WbDiaIn
    };

    private static string ToWpfMathFormula(string latex) =>
        latex.Replace(@"\!", "").Replace(@"\;", @"\,");

    [RelayCommand]
    private void Calculate() => CalculateCore(syncSliders: true);

    private void CalculateCore(bool syncSliders)
    {
        Trace.Clear(); RenderedEquations.Clear(); Messages.Clear(); Sweep.Clear();
        var built = Build();
        var r = CompletionEfficiencyCalculator.Run(built, Session.Charts);
        foreach (var e in r.Errors) Messages.Add("ERROR: " + e);
        if (!r.IsValid)
        {
            HasResult = false;
            Summary = "Calculation not possible - see messages.";
            SweepPoints = Array.Empty<SkinSweepPoint>();
            return;
        }

        // Cross-check DeltaP against active well's reservoir pressure if specified
        double pe = Session.Input.ReservoirPressurePsi is double pRes && pRes > 0 ? pRes : Math.Max(2500, DeltaP + 800);
        if (Session.Input.ReservoirPressurePsi is double pRes2 && DeltaP >= pRes2)
            Messages.Add($"Note: Drawdown ΔP ({DeltaP:0.#} psi) ≥ active well Pe ({pRes2:0.#} psi) — charts assume Pe = {DeltaP + 500:0.#} psi.");
        ReservoirP = Math.Max(pe, DeltaP + 500);
        EffectiveRs = Rs.HasValue && Rs.Value > Rw ? Rs.Value : Math.Clamp(Rw * 8.0, 1.5, Math.Max(2.0, Re * 0.15));

        int eqNum = 1;
        foreach (var t in r.Trace)
        {
            Trace.Add(t);
            if (!string.IsNullOrWhiteSpace(t.Latex))
                RenderedEquations.Add(new RenderedEquation($"({eqNum++})", t.Step, t.Source, ToWpfMathFormula(t.Latex)));
        }
        foreach (var w in r.Warnings) Messages.Add("Note: " + w);
        Session.Efficiency = r;

        HasResult = true;
        IdealQ = r.IdealRateStbd;
        ActualQ = r.ActualRateStbd;
        SfmVal = r.Sfm;
        ScCorVal = r.ScCorrected;
        SppVal = r.Spp;
        TotalSkinVal = r.TotalSkin;
        DeltaPSkinVal = r.DeltaPSkinPsi;
        FlowEfficiencyVal = r.FlowEfficiencyFromPressure;

        double pctIdeal = r.IdealRateStbd > 0 ? (r.ActualRateStbd / r.IdealRateStbd) * 100.0 : 0;
        double pctDp = DeltaP > 0 ? (r.DeltaPSkinPsi / DeltaP) * 100.0 : 0;
        RateKpi = $"{r.ActualRateStbd:0.#} STB/D";
        RateSub = $"{pctIdeal:0.#}% of Q_ideal ({r.IdealRateStbd:0.#} STB/D)";
        SkinKpi = $"{r.TotalSkin:+0.##;-0.##;0}";
        SkinSub = $"Sfm {r.Sfm:0.##} • Sc(cor) {r.ScCorrected:0.##} • Spp {r.Spp:0.##}";
        DpSkinKpi = $"{r.DeltaPSkinPsi:0.#} psi";
        DpSkinSub = $"{pctDp:0.#}% of {DeltaP:0.#} psi drawdown";
        FeKpi = $"{r.FlowEfficiencyFromPressure:0.###}";
        FeClassification = r.Classification.ToString();

        double stimSkin = -2.0 + r.ScCorrected + r.Spp;
        double lnRatio = SkinCalculator.LnRatio(built.Flow);
        if (lnRatio + stimSkin > 0.2)
        {
            StimulatedQ = SkinCalculator.ActualRate(built.Flow, stimSkin);
            double gain = StimulatedQ - r.ActualRateStbd;
            double gainPct = r.ActualRateStbd > 0 ? (gain / r.ActualRateStbd) * 100.0 : 0;
            UpliftInsight = gain > 5
                ? $"Stimulation opportunity: matrix acidizing to S_fm = −2.0 lifts rate to {StimulatedQ:0.#} STB/D (+{gain:0.#} STB/D, +{gainPct:0.#}%)."
                : $"Well is already operating near or above stimulated rate ({r.ActualRateStbd:0.#} STB/D).";
        }
        else
        {
            StimulatedQ = 0;
            UpliftInsight = "Use the What-If sliders to explore perforation interval (hp) and skin sensitivity.";
        }

        Summary = $"Ideal rate {r.IdealRateStbd:0.#} STB/D   |   Actual rate {r.ActualRateStbd:0.#} STB/D\n" +
                  $"Sfm {r.Sfm:0.###}   Spp {r.Spp:0.###}   Sc(cor) {r.ScCorrected:0.###}   St {r.TotalSkin:0.###}\n" +
                  $"Skin pressure drop {r.DeltaPSkinPsi:0.#} psi   |   FE {r.FlowEfficiencyFromPressure:0.###} (log check {r.FlowEfficiencyFromLog:0.###})   =>   {r.Classification}";
        LatexEquations = CompletionEfficiencyCalculator.ToLatexBlock(r);

        var pts = new List<SkinSweepPoint>();
        foreach (var x in CompletionEfficiencyCalculator.SkinSweep(built.Flow, -3, 20, 1))
        {
            if (!double.IsFinite(x.Q) || !double.IsFinite(x.FE)) continue;
            Sweep.Add(new SweepRow($"{x.St:0.#}", $"{x.Q:0.#}", $"{x.FE:0.###}"));
            pts.Add(new SkinSweepPoint(x.St, x.Q, x.FE));
        }
        SweepPoints = pts;

        if (syncSliders) SyncSlidersFromInputs();
    }

    [RelayCommand]
    private void SimulateAcidizing()
    {
        SfmOverride = -2.0;
        CalculateCore(syncSliders: true);
        Session.Notify("Simulated matrix acidizing (S_fm = −2.0).", ToastKind.Success);
    }

    [RelayCommand]
    private void SimulateFullPenetration()
    {
        Hp = H;
        SppManual = 0;
        CalculateCore(syncSliders: true);
        Session.Notify($"Simulated full penetration (h_p = h = {H:0.#} ft, S_pp = 0).", ToastKind.Success);
    }

    [RelayCommand]
    private void LoadExample()
    {
        ApplyInput(WorkedExample.Input());
        Calculate();
        RunAudit();
        Session.Notify("Loaded CH2 PDF worked example (pp. 48–49) & ran independent audit.", ToastKind.Info);
    }

    private static string CsvEscape(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
            ? $"\"{s.Replace("\"", "\"\"")}\""
            : s;
    }

    [RelayCommand]
    private void ExportSweepCsv()
    {
        if (Sweep.Count == 0) { Session.Notify("Run Calculate first to generate sensitivity data.", ToastKind.Warning); return; }
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "CSV File|*.csv", FileName = $"{well}-skin-sensitivity.csv" };
        if (d.ShowDialog() != true) return;
        var sb = new StringBuilder();
        sb.AppendLine("Total_Skin_St,Rate_STBD,Flow_Efficiency_FE");
        foreach (var row in Sweep)
            sb.AppendLine($"{CsvEscape(row.St)},{CsvEscape(row.Q)},{CsvEscape(row.FE)}");
        File.WriteAllText(d.FileName, sb.ToString(), Encoding.UTF8);
        Session.Notify($"Exported sensitivity CSV: {Path.GetFileName(d.FileName)}", ToastKind.Success);
    }

    [RelayCommand]
    private void ExportTraceCsv()
    {
        if (Trace.Count == 0) { Session.Notify("Run Calculate first to generate trace data.", ToastKind.Warning); return; }
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "CSV File|*.csv", FileName = $"{well}-calculation-trace.csv" };
        if (d.ShowDialog() != true) return;
        var sb = new StringBuilder();
        sb.AppendLine("Step,Equation,Substitution,Result,Source");
        foreach (var t in Trace)
            sb.AppendLine($"{CsvEscape(t.Step)},{CsvEscape(t.Equation)},{CsvEscape(t.Substitution)},{t.Value:0.####},{CsvEscape(t.Source)}");
        File.WriteAllText(d.FileName, sb.ToString(), Encoding.UTF8);
        Session.Notify($"Exported calculation trace CSV: {Path.GetFileName(d.FileName)}", ToastKind.Success);
    }

    [RelayCommand]
    private void CopyLatex()
    {
        if (!string.IsNullOrWhiteSpace(LatexEquations)) System.Windows.Clipboard.SetText(LatexEquations);
        Messages.Add("Copied LaTeX equations to clipboard.");
        Session.Notify("Copied LaTeX equation block to clipboard.", ToastKind.Success);
    }

    [RelayCommand]
    private void RunAudit()
    {
        Audit.Clear();
        foreach (var a in WorkedExample.Audit())
            Audit.Add(new AuditView(a.Item, a.Printed.ToString("0.###"), a.Computed.ToString("0.###"), a.Agrees ? "agrees" : "DIFFERS", a.Comment));
    }

    [RelayCommand]
    private void FillFromWizard()
    {
        var i = Session.Input;
        if (i.PermeabilityMd is double k) K = k;
        if (i.PayThicknessFt is double h) H = h;
        if (i.OilViscosityCp is double mu) Mu = mu;
        if (i.Bo is double bo) Bo = bo;
        if (i.DrainageRadiusFt is double re) Re = re;
        if (i.WellboreRadiusFt is double rw) Rw = rw;
        if (i.ReservoirPressurePsi is double pe && i.BottomholePressurePsi is double pwf && pe > pwf) DeltaP = pe - pwf;
        var z = i.Zones[0];
        if (z.PerfTopFt is double a && z.PerfBottomFt is double b && b > a) Hp = Math.Min(b - a, H > 0 ? H : b - a);
        else if (H > 0) Hp = H;
        if (i.ShotsPerFoot is double s) Spf = s;
        if (i.PenetrationIn is double p) Penetration = p;
        PerfDiaIn = i.PerfDiameterIn;
        Phasing = i.Phasing == PhasingKind.OneSide ? PerfPhasing.OneSide : i.Phasing == PhasingKind.Deg180 ? PerfPhasing.Deg180 : PerfPhasing.Deg120;
        SfmOverride = null;
        KSkin = i.SkinZonePermeabilityMd;
        Rs = i.SkinZoneRadiusFt;
        SyncSlidersFromInputs();
        Messages.Clear();
        Messages.Add("Values synced from the wizard where available (zone 1 perforated interval used for hp). Enter chart readings to calculate.");
    }

    [RelayCommand]
    private void ImportCharts()
    {
        var d = new OpenFileDialog { Filter = "Chart JSON|fig-*.json|JSON|*.json", Multiselect = true, Title = "Import digitized chart datasets" };
        if (d.ShowDialog() != true) return;
        foreach (var f in d.FileNames) { try { Session.Charts.LoadFromFile(f); } catch (Exception ex) { Messages.Add($"Could not load {f}: {ex.Message}"); } }
        UpdateChartStatus();
        Session.Notify($"Imported {d.FileNames.Length} chart dataset file(s).", ToastKind.Success);
    }
}
