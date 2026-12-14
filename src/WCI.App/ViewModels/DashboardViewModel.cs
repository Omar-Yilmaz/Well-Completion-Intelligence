using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WCI.App.Services;
using WCI.Core;

namespace WCI.App.ViewModels;

public sealed record StatCard(string Title, string Value, string Detail = "");

public sealed partial class DashboardViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    public ObservableCollection<StatCard> Cards { get; } = new();
    public ObservableCollection<ReadyCase> FilteredCases { get; } = new();
    public string[] Categories { get; } = { "All", "Kirkuk / Iraq", "Sand Control", "Multi-Zone", "Textbook" };

    [ObservableProperty] private string _selectedCategory = "All";
    [ObservableProperty] private string _statusBanner = "Select a ready-to-use engineering case below or start a new well design.";
    [ObservableProperty] private double _suitabilityScore;
    [ObservableProperty] private string _suitabilityLabel = "No analysis yet";
    [ObservableProperty] private double _flowEfficiencyPct;
    [ObservableProperty] private string _flowEfficiencyLabel = "Run calculator for FE";

    public DashboardViewModel(ProjectSession s)
    {
        Session = s;
        s.PropertyChanged += (_, __) => Refresh();
        ApplyFilter();
        Refresh();
    }

    partial void OnSelectedCategoryChanged(string value) => ApplyFilter();

    [RelayCommand]
    private void SetCategory(string? cat)
    {
        if (!string.IsNullOrWhiteSpace(cat)) SelectedCategory = cat;
    }

    private void ApplyFilter()
    {
        FilteredCases.Clear();
        foreach (var rc in ReadyCases.All)
        {
            string hay = $"{rc.Title} {rc.Category} {rc.Badge} {rc.Summary}".ToLowerInvariant();
            bool match = SelectedCategory switch
            {
                "Kirkuk / Iraq" => hay.Contains("kirkuk") || hay.Contains("iraq") || hay.Contains("avanah") || hay.Contains("rumaila") || hay.Contains("bai hassan") || hay.Contains("zubair"),
                "Sand Control" => hay.Contains("sand") || hay.Contains("gravel") || hay.Contains("screen") || hay.Contains("liner"),
                "Multi-Zone" => hay.Contains("multi") || hay.Contains("dual") || hay.Contains("zone") || hay.Contains("parallel") || hay.Contains("commingl"),
                "Textbook" => hay.Contains("ch2") || hay.Contains("pdf") || hay.Contains("worked") || hay.Contains("textbook"),
                _ => true
            };
            if (match) FilteredCases.Add(rc);
        }
    }

    [RelayCommand]
    private void LoadCase(ReadyCase? rc)
    {
        if (rc == null) return;
        Session.LoadCase(rc);
        StatusBanner = $"Loaded ready case: {rc.Title} — analyzed and casing schematic generated.";
        Session.Notify($"Loaded '{rc.Title}' — schematic & analysis ready.", ToastKind.Success);
        Refresh();
    }

    [RelayCommand] private void OpenWizard() => Session.Navigate("wizard");
    [RelayCommand] private void OpenSchematic() => Session.Navigate("schematic");
    [RelayCommand] private void OpenRecommendation() => Session.Navigate("recommendation");
    [RelayCommand] private void OpenEfficiency() => Session.Navigate("efficiency");
    [RelayCommand] private void OpenReports() => Session.Navigate("reports");

    public void Refresh()
    {
        var i = Session.Input; var r = Session.Recommendation;
        var flags = new[] { (i.Sand, "Sand"), (i.ExcessWater, "Water"), (i.ExcessGas, "Gas"), (i.WaterConing, "Water coning"), (i.GasConing, "Gas coning"), (i.LowPressure, "Low pressure"),
            (i.Corrosive, "Corrosion"), (i.FormationDamage, "Formation damage"), (i.HighRate, "High rate"), (i.FormationInstability, "Instability") }.Where(x => x.Item1).Select(x => x.Item2).ToList();
        Cards.Clear();
        void A(string t, string v, string d = "") => Cards.Add(new StatCard(t, string.IsNullOrWhiteSpace(v) ? "-" : v, d));
        A("Active well", i.WellName, $"{i.Field}");
        A("Design status", r == null ? "No analysis yet" : r.Status.ToString(), i.Reservoir);
        A("Well & trajectory", $"{i.Fluid} • {i.Path}", i.MdFt.HasValue ? $"MD {i.MdFt:0} ft" : "Depth not set");
        A("Casing program", i.ProdCasingOdIn.HasValue ? $"{i.ProdCasingOdIn:0.###}\" Prod Csg" : "Not specified",
            i.SurfaceCasingOdIn.HasValue ? $"Surf {i.SurfaceCasingOdIn:0.###}\" • Tbg {i.TubingOdIn?.ToString("0.###") ?? "-"}\"" : i.CasingGradeWeight);
        A("Primary challenge", flags.Count == 0 ? "None flagged" : string.Join(", ", flags.Take(2)), $"{i.ZoneCount} productive zone(s)");
        A("Recommended interface", Session.Selected == null ? (r == null ? "-" : "See status") : Session.OptionName(Session.Selected.InterfaceId),
            Session.Selected == null ? "" : $"Suitability {Session.Selected.Suitability}/100");

        SuitabilityScore = Session.Selected?.Suitability ?? 0;
        SuitabilityLabel = Session.Selected == null
            ? "Run wizard analysis"
            : $"{Session.Selected.Label} — {Session.Selected.Suitability}/100";

        if (Session.Efficiency is { IsValid: true } eff)
        {
            FlowEfficiencyPct = Math.Clamp(eff.FlowEfficiencyFromPressure * 100.0, 0, 100);
            FlowEfficiencyLabel = $"FE {eff.FlowEfficiencyFromPressure:0.##} ({eff.ActualRateStbd:0.#} STB/D • {eff.Classification})";
        }
        else
        {
            FlowEfficiencyPct = 0;
            FlowEfficiencyLabel = "Not calculated — open Perforation & Efficiency";
        }
    }
}
