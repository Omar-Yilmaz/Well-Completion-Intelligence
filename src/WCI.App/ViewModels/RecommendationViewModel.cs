using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WCI.App.Services;
using WCI.Core;

namespace WCI.App.ViewModels;

public sealed record RankRow(string Name, string Score, string Suitability, string Pages, string Detail);
public sealed class LayerCard
{
    public string Title { get; init; } = ""; public string Status { get; init; } = ""; public string Note { get; init; } = "";
    public List<RankRow> Ranked { get; init; } = new(); public List<RankRow> Rejected { get; init; } = new();
}
public sealed record AssemblyChoice(AssemblyCandidate Candidate, string Label, double SuitabilityValue, string Detail);

public sealed partial class RecommendationViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    public ObservableCollection<LayerCard> Layers { get; } = new();
    public ObservableCollection<AssemblyChoice> Choices { get; } = new();
    public ObservableCollection<string> Missing { get; } = new();
    [ObservableProperty] private string _statusText = "Run the wizard analysis first.";
    [ObservableProperty] private string _whyText = "";
    [ObservableProperty] private AssemblyChoice? _selectedChoice;
    private bool _updating;

    public RecommendationViewModel(ProjectSession s)
    {
        Session = s;
        s.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(ProjectSession.Recommendation) or nameof(ProjectSession.Explanation)) Rebuild(); };
        Rebuild();
    }

    partial void OnSelectedChoiceChanged(AssemblyChoice? value) { if (!_updating && value != null) Session.Select(value.Candidate); }

    [RelayCommand] private void OpenSchematic() => Session.Navigate("schematic");
    [RelayCommand] private void OpenComparison() => Session.Navigate("comparison");
    [RelayCommand]
    private void Reanalyze()
    {
        Session.Analyze();
        Session.Notify("Re-evaluated completion rules and updated recommendations.", ToastKind.Success);
    }

    private void Rebuild()
    {
        _updating = true;
        Layers.Clear(); Choices.Clear(); Missing.Clear();
        var r = Session.Recommendation;
        if (r == null) { StatusText = "Run the wizard analysis first."; WhyText = ""; _updating = false; return; }
        StatusText = $"{r.Status}: {r.StatusMessage}";
        foreach (var l in r.Layers.Values)
        {
            Layers.Add(new LayerCard
            {
                Title = l.Layer switch { Layer.Interface => "Layer A - Reservoir interface", Layer.Flow => "Layer B - Flow configuration", Layer.Zonal => "Layer C - Zonal architecture", _ => "Layer E - Perforation strategy" },
                Status = l.Status.ToString(), Note = l.Note,
                Ranked = l.Ranked.Select(x => new RankRow(x.Option.Name, $"{x.Score:+0.#;-0.#;0}", $"{x.Suitability}/100", $"p.{x.Option.Pages}", string.Join(" | ", x.Hits.Select(h => $"{(h.Rule.Effect == RuleEffect.Favor ? "+" : "-")}{h.Rule.Weight:0.#} {h.Rule.Reason}")))).ToList(),
                Rejected = l.Rejected.Select(x => new RankRow(x.Option.Name, "REJECTED", "0/100", $"p.{x.Option.Pages}", x.ExclusionReason)).ToList()
            });
        }
        foreach (var m in r.Missing) Missing.Add($"[{m.Severity}] {m.Message}");
        foreach (var a in Session.AllAssemblies)
            Choices.Add(new AssemblyChoice(a, $"{a.Label}  —  {a.Suitability}/100", a.Suitability, string.Join(" + ", a.OptionIds.Select(Session.OptionName))));
        SelectedChoice = Choices.FirstOrDefault(c => c.Candidate == Session.Selected);
        var ex = Session.Explanation;
        WhyText = ex == null ? "" : string.Join("\n", new[]
        {
            "WHY THIS COMPLETION? - " + ex.Title, "", "Conditions / PDF criteria supporting the choice:", Lines(ex.Supporting), "", "Limitations and counter-indications:", Lines(ex.Limiting.Concat(ex.Limitations)),
            "", "Why other candidates rank lower or were rejected:", Lines(ex.WhyOthersRankedLower), "", "Missing or assumed inputs:", Lines(ex.MissingOrAssumed), "", "Further engineering evaluation required:", Lines(ex.FurtherEvaluation), "", r.Disclaimer
        });
        _updating = false;
    }

    private static string Lines(IEnumerable<string> l) { var a = l.Distinct().ToList(); return a.Count == 0 ? "  (none)" : string.Join("\n", a.Select(x => "  - " + x)); }
}
