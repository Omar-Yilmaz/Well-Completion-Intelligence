using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WCI.App.Services;

namespace WCI.App.ViewModels;

public sealed record NavItem(string Key, string Title, string Glyph, object Vm, Action? Prepare = null);

public sealed partial class MainViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    private readonly AppSettings _settings;
    private readonly WizardViewModel _wizard;
    public ObservableCollection<NavItem> Items { get; } = new();
    [ObservableProperty] private NavItem? _selected;
    [ObservableProperty] private object? _current;
    [ObservableProperty] private string _themeButtonLabel = "Light Mode";
    [ObservableProperty] private string _themeButtonGlyph = "\uE706";
    [ObservableProperty] private string _healthBadgeText = "Ready";
    [ObservableProperty] private bool _showShortcuts;

    public MainViewModel(ProjectSession s, AppSettings settings, DashboardViewModel dash, WizardViewModel wiz, RecommendationViewModel rec, ComparisonViewModel cmp, SchematicViewModel sch,
                         EfficiencyViewModel eff, LibraryViewModel lib, ReportsViewModel rep, ProjectsViewModel prj, SettingsViewModel set)
    {
        Session = s;
        _settings = settings;
        _wizard = wiz;
        UpdateThemeIndicator(settings.Dark);
        ThemeService.ThemeChanged += UpdateThemeIndicator;

        // Streamlined 10-module studio navigation (removed redundant Well Data / Reservoir wizard duplicates)
        void Add(string k, string t, string g, object vm, Action? p = null) => Items.Add(new NavItem(k, t, g, vm, p));
        Add("dashboard", "Dashboard & Ready Cases", "\uE80F", dash, dash.Refresh);
        Add("wizard", "Well Design Wizard", "\uE710", wiz);
        Add("recommendation", "Completion Recommendation", "\uE73E", rec);
        Add("schematic", "Casing & Schematic Designer", "\uE70F", sch);
        Add("comparison", "Completion Comparison", "\uE8FD", cmp, cmp.Refresh);
        Add("efficiency", "Efficiency & Live Plots", "\uE9D2", eff);
        Add("library", "Equipment Library", "\uE719", lib);
        Add("reports", "DOCX, PDF & LaTeX Reports", "\uE8A5", rep);
        Add("projects", "Saved Projects", "\uE8B7", prj, prj.Refresh);
        Add("settings", "Settings & Unit Converter", "\uE713", set);

        s.NavigateRequested += key =>
        {
            if (key == "welldata") { _wizard.CurrentStage = 0; key = "wizard"; }
            else if (key == "reservoir") { _wizard.CurrentStage = 1; key = "wizard"; }
            var item = Items.FirstOrDefault(i => i.Key == key) ?? Items[0];
            Selected = item;
        };
        s.PropertyChanged += (_, _) => UpdateHealthBadge();
        UpdateHealthBadge();
        Selected = Items[0];
    }

    private void UpdateHealthBadge()
    {
        var parts = new List<string>();
        if (Session.Selected != null) parts.Add($"Suitability {Session.Selected.Suitability}/100");
        if (Session.Efficiency is { IsValid: true } e) parts.Add($"FE {e.FlowEfficiencyFromPressure:0.##}");
        HealthBadgeText = parts.Count == 0 ? "Not analyzed" : string.Join("  •  ", parts);
    }

    private void UpdateThemeIndicator(bool dark)
    {
        ThemeButtonLabel = dark ? "Light Mode" : "Dark Mode";
        ThemeButtonGlyph = dark ? "\uE706" : "\uE708";
    }

    [RelayCommand] private void OpenSchematic() => Session.Navigate("schematic");
    [RelayCommand] private void OpenReports() => Session.Navigate("reports");
    [RelayCommand] private void ToggleShortcuts() => ShowShortcuts = !ShowShortcuts;
    [RelayCommand] private void CloseShortcuts() => ShowShortcuts = false;

    [RelayCommand]
    private void QuickReanalyze()
    {
        Session.Analyze();
        Session.Notify("Re-evaluated completion rules and rebuilt schematic.", ToastKind.Success);
    }

    [RelayCommand]
    private void NavigateIndex(string? indexStr)
    {
        if (int.TryParse(indexStr, out int idx) && idx >= 1 && idx <= Items.Count)
            Selected = Items[idx - 1];
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        _settings.Dark = !_settings.Dark;
        ThemeService.Apply(_settings.Dark);
        _settings.Save();
        Session.Notify(_settings.Dark ? "Switched to Dark Theme." : "Switched to Light Theme.", ToastKind.Info);
    }

    partial void OnSelectedChanged(NavItem? value)
    {
        if (value == null) return;
        value.Prepare?.Invoke();
        Current = value.Vm;
    }
}
