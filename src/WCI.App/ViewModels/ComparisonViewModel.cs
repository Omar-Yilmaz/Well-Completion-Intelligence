using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Media.Imaging;
using WCI.App.Services;
using WCI.Core;
using WCI.Schematics;

namespace WCI.App.ViewModels;

public sealed record ComparisonColumn(AssemblyCandidate Candidate, string Label, string Suitability, double SuitabilityValue, string Assembly, bool IsSelected, BitmapSource? Image);
public sealed record ComparisonRow(string Category, string Basis, string[] Cells);

public sealed partial class ComparisonViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    public ObservableCollection<ComparisonColumn> Columns { get; } = new();
    public ObservableCollection<ComparisonRow> Rows { get; } = new();
    [ObservableProperty] private string _note = "Run an analysis to compare up to four assemblies.";

    private static readonly (string Cat, string[] Facts)[] Groups =
    {
        ("Formation compatibility", new[]{"lithology","formationInstability","formationDamage"}),
        ("Sand control", new[]{"sand"}),
        ("Water / gas control", new[]{"waterOrGas","zonalIsolation","selectiveStim","isolationMandatory"}),
        ("Production potential", new[]{"highRate"}),
        ("Workover accessibility", new[]{"zoneWorkover","difficultWorkover"}),
        ("Artificial lift", new[]{"liftType","artificialLift","lowPressure","liftAllZones"}),
    };

    public ComparisonViewModel(ProjectSession s) => Session = s;

    [RelayCommand]
    private void SelectAssembly(ComparisonColumn? col)
    {
        if (col == null) return;
        Session.Select(col.Candidate);
        Session.Notify($"Selected '{col.Label}' as the active completion design.", ToastKind.Success);
        Refresh();
    }

    public void Refresh()
    {
        Columns.Clear(); Rows.Clear();
        var r = Session.Recommendation;
        var asms = Session.AllAssemblies.Take(4).ToList();
        if (r == null || asms.Count == 0) { Note = "No assemblies to compare (run an analysis with a defensible result)."; return; }
        Note = "Rating rows are QUALITATIVE: net score of fired PDF rules in that category (+ favors, - penalizes). Click 'Use This Design' on any card to make it active.";

        foreach (var a in asms)
        {
            var m = SchematicBuilder.Build(Session.Input, a);
            bool isSel = ReferenceEquals(a, Session.Selected);
            Columns.Add(new ComparisonColumn(a, a.Label, $"{a.Suitability}/100", a.Suitability, string.Join(" + ", a.OptionIds.Select(Session.OptionName)), isSel, SchematicDrawing.ToBitmap(SchematicDrawing.ToPng(m, null, 0.8))));
        }

        IEnumerable<OptionEvaluation> Evals(AssemblyCandidate a) =>
            a.OptionIds.Select(id => r.Layers.Values.SelectMany(l => l.Ranked.Concat(l.Rejected)).FirstOrDefault(e => e.Option.Id == id)).Where(e => e != null)!;

        foreach (var (cat, facts) in Groups)
            Rows.Add(new ComparisonRow(cat, "qualitative (PDF rules)", asms.Select(a =>
            {
                var ev = Evals(a).ToList();
                if (ev.Any(e => e.Excluded && e.Hits.Any(h => h.Rule.Effect == RuleEffect.Exclude && h.Rule.Conditions.Any(c => facts.Contains(c.Fact))))) return "EXCLUDED (hard constraint)";
                double net = ev.SelectMany(e => e.Hits).Where(h => h.Rule.Effect != RuleEffect.Exclude && h.Rule.Conditions.Any(c => facts.Contains(c.Fact)))
                               .Sum(h => h.Rule.Effect == RuleEffect.Favor ? h.Rule.Weight : -h.Rule.Weight);
                return net == 0 ? "neutral / no data" : $"{net:+0.#;-0.#}";
            }).ToArray()));

        Rows.Add(new ComparisonRow("Mechanical complexity", "derived: equipment count + strings", asms.Select(a => $"{a.EquipmentIds.Count} equipment types").ToArray()));
        Rows.Add(new ComparisonRow("Cost", "not estimated", asms.Select(_ => "no cost data supplied").ToArray()));
        Rows.Add(new ComparisonRow("Reliability and risk", "count of PDF limitations + warnings", asms.Select(a =>
            $"{a.OptionIds.Sum(id => (Session.Knowledge.Options.FirstOrDefault(o => o.Id == id)?.Limitations.Count ?? 0))} limitations, {a.Warnings.Count} warnings").ToArray()));
        Rows.Add(new ComparisonRow("Calculated productivity", "only if efficiency calc was run", asms.Select(_ => Session.Efficiency is { IsValid: true } e ? $"FE {e.FlowEfficiencyFromPressure:0.00} (same perforation data)" : "not calculated").ToArray()));
    }
}
