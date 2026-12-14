using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using WCI.Calculations;
using WCI.Core;
using WCI.Data;
using WCI.Schematics;

namespace WCI.App.Services;

public enum ToastKind { Info, Success, Warning }
public sealed record ToastMessage(string Text, ToastKind Kind = ToastKind.Info);

/// <summary>Portable JSON envelope for sharing individual well completion projects (.wci.json).</summary>
public sealed class ProjectExportBundle
{
    public string SchemaVersion { get; set; } = "3.0";
    public DateTime ExportedUtc { get; set; } = DateTime.UtcNow;
    public string ProjectName { get; set; } = "";
    public WellInput Input { get; set; } = new();
    public EfficiencyResult? Efficiency { get; set; }
    public Dictionary<string, double> Overrides { get; set; } = new();
}

public static class AppPaths
{
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WellCompletionIntelligence");
    public static string Db => Path.Combine(Root, "wci.db");
    public static string Logs => Path.Combine(Root, "logs");
    public static string Settings => Path.Combine(Root, "settings.json");
    public static string Charts => Path.Combine(AppContext.BaseDirectory, "data", "charts");
    public static string Assets => Path.Combine(AppContext.BaseDirectory, "Assets");
    public static string UniversityLogo => Path.Combine(Assets, "kik.png");
    public static string CollegeLogo => Path.Combine(Assets, "eng1.png");
    public static void Ensure() { Directory.CreateDirectory(Root); Directory.CreateDirectory(Logs); }

    public static string SanitizeFileName(string? name, string fallback = "Well")
    {
        if (string.IsNullOrWhiteSpace(name)) return fallback;
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(name.Trim().Select(c => invalid.Contains(c) ? '-' : c).ToArray());
        return string.IsNullOrWhiteSpace(clean) ? fallback : clean;
    }
}

public sealed class AppSettings
{
    public bool Dark { get; set; } = true;
    public string Engineer { get; set; } = "Omar Yilmaz Ezzeldin";
    public string Company { get; set; } = "University of Kirkuk — College of Engineering — Department of Petroleum Engineering";
    public string LogoPath { get; set; } = "";
    public static AppSettings Load() { try { return File.Exists(AppPaths.Settings) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.Settings)) ?? new() : new(); } catch { return new(); } }
    public void Save() => File.WriteAllText(AppPaths.Settings, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
}

/// <summary>Shared state of the open project; every view model reads and writes through it.</summary>
public sealed partial class ProjectSession : ObservableObject
{
    public RecommendationEngine Engine { get; }
    public IKnowledgeSource Knowledge { get; }
    public ChartRegistry Charts { get; } = new();

    public event Action<ReadyCase>? CaseLoaded;
    public event Action? DefaultsUpdated;
    public event Action<ToastMessage>? ToastRequested;

    [ObservableProperty] private WellInput _input = new();
    [ObservableProperty] private RecommendationResult? _recommendation;
    [ObservableProperty] private Explanation? _explanation;
    [ObservableProperty] private AssemblyCandidate? _selected;
    [ObservableProperty] private EfficiencyResult? _efficiency;
    [ObservableProperty] private SchematicModel? _schematic;
    [ObservableProperty] private int? _projectId;
    [ObservableProperty] private int _revision = 1;
    [ObservableProperty] private DateTime? _lastSaved;
    [ObservableProperty] private string _activeCaseTitle = "";
    public ReadyCase? ActiveCase { get; private set; }
    public Dictionary<string, double> Overrides { get; set; } = new();

    public ProjectSession(IKnowledgeSource k)
    {
        Knowledge = k; Engine = new RecommendationEngine(k);
        Charts.LoadFolder(AppPaths.Charts);
    }

    public void NotifyDefaultsUpdated() => DefaultsUpdated?.Invoke();
    public void Notify(string message, ToastKind kind = ToastKind.Info) => ToastRequested?.Invoke(new ToastMessage(message, kind));

    public void Analyze()
    {
        Recommendation = Engine.Evaluate(Input);
        Selected = Recommendation.Primary;
        Explanation = Selected == null ? null : Engine.Explain(Recommendation, Selected);
        Overrides.Clear();
        RebuildSchematic();
    }

    public void LoadCase(ReadyCase rc)
    {
        ActiveCase = rc;
        Input = rc.CreateInput();
        ProjectId = null;
        Revision = 1;
        LastSaved = null;
        ActiveCaseTitle = rc.Title;
        Efficiency = rc.CreateEfficiency?.Invoke() is { } effIn
            ? CompletionEfficiencyCalculator.Run(effIn, Charts)
            : null;
        Analyze();
        CaseLoaded?.Invoke(rc);
    }

    public void ClearActiveCase()
    {
        ActiveCase = null;
        ActiveCaseTitle = "";
    }

    public void Select(AssemblyCandidate a)
    {
        if (Recommendation == null) return;
        Selected = a; Explanation = Engine.Explain(Recommendation, a); Overrides.Clear(); RebuildSchematic();
    }

    public void RebuildSchematic() => Schematic = Selected == null ? null : SchematicBuilder.Build(Input, Selected, Overrides);

    public string OptionName(string? id) => id == null ? "-" : Knowledge.Options.FirstOrDefault(o => o.Id == id)?.Name ?? id;
    public IEnumerable<AssemblyCandidate> AllAssemblies => Recommendation?.Primary == null ? Enumerable.Empty<AssemblyCandidate>() : new[] { Recommendation.Primary }.Concat(Recommendation.Alternatives);
}

public static class Enums
{
    public static Array Objectives { get; } = Enum.GetValues(typeof(WellObjective));
    public static Array Fluids { get; } = Enum.GetValues(typeof(FluidType));
    public static Array Paths { get; } = Enum.GetValues(typeof(WellPath));
    public static Array Lithologies { get; } = Enum.GetValues(typeof(Lithology));
    public static Array Consolidations { get; } = Enum.GetValues(typeof(Consolidation));
    public static Array Drives { get; } = Enum.GetValues(typeof(DriveMechanism));
    public static Array Severities { get; } = Enum.GetValues(typeof(SandSeverity));
    public static Array LiftTypes { get; } = Enum.GetValues(typeof(LiftType));
    public static Array PerfMethods { get; } = Enum.GetValues(typeof(PerfMethod));
    public static Array Phasings { get; } = Enum.GetValues(typeof(PhasingKind));
    public static Array EffPhasings { get; } = Enum.GetValues(typeof(PerfPhasing));
    public static int[] ZoneCounts { get; } = { 1, 2, 3, 4 };
}
