using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WCI.App.Services;
using WCI.Core;

namespace WCI.App.ViewModels;

public sealed partial class WizardViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    public string[] Stages { get; } = { "1 Well identification", "2 Reservoir and formation", "3 Production challenges", "4 Zonal architecture", "5 Wellbore geometry", "6 Perforation and flow", "7 Operational constraints", "8 Review and analyze" };
    public IReadOnlyList<ReadyCase> Cases => ReadyCases.All;
    public ObservableCollection<ZoneInput> VisibleZones { get; } = new();
    public ObservableCollection<ValidationIssue> Issues { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StageNumber))]
    [NotifyPropertyChangedFor(nameof(StageProgressText))]
    [NotifyCanExecuteChangedFor(nameof(NextCommand))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    private int _currentStage;

    public int StageNumber => CurrentStage + 1;
    public string StageProgressText => $"Step {StageNumber} of {Stages.Length} — {Stages[Math.Clamp(CurrentStage, 0, Stages.Length - 1)]}";

    [ObservableProperty] private bool _showPerfFields = true;
    [ObservableProperty] private string _message = "";
    [ObservableProperty] private ReadyCase? _selectedCase;

    public WizardViewModel(ProjectSession s)
    {
        Session = s;
        SelectedCase = s.ActiveCase ?? ReadyCases.All.FirstOrDefault();
        s.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ProjectSession.Input)) Attach(); };
        Attach();
    }

    private WellInput? _watched;
    private void Attach()
    {
        if (_watched != null) _watched.PropertyChanged -= OnInputChanged;
        _watched = Session.Input; _watched.PropertyChanged += OnInputChanged; RefreshZones();
    }
    private void OnInputChanged(object? s, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == nameof(WellInput.ZoneCount)) RefreshZones(); }
    private void RefreshZones()
    {
        VisibleZones.Clear();
        foreach (var z in Session.Input.Zones.Take(Math.Clamp(Session.Input.ZoneCount, 1, 4))) VisibleZones.Add(z);
    }

    partial void OnCurrentStageChanged(int value) { if (value == 7) Validate(); }

    private bool CanNext() => CurrentStage < 7;
    private bool CanBack() => CurrentStage > 0;

    [RelayCommand(CanExecute = nameof(CanNext))] private void Next() { if (CurrentStage < 7) CurrentStage++; }
    [RelayCommand(CanExecute = nameof(CanBack))] private void Back() { if (CurrentStage > 0) CurrentStage--; }

    [RelayCommand]
    private void LoadSelectedCase()
    {
        if (SelectedCase == null) return;
        Session.LoadCase(SelectedCase);
        Message = $"Loaded ready case: {SelectedCase.Title}. Edit any parameters or click Analyze.";
        Validate();
    }

    [RelayCommand]
    private void Validate()
    {
        Issues.Clear();
        foreach (var i in WellValidator.Validate(Session.Input)) Issues.Add(i);
        Message = Issues.Any(i => i.Level == IssueLevel.Error) ? "Fix the errors before analysis." : $"{Issues.Count} note(s). Ready to analyze.";
    }

    [RelayCommand]
    private void Analyze()
    {
        Validate();
        if (Issues.Any(i => i.Level == IssueLevel.Error)) return;
        Session.Analyze();
        Session.Navigate("recommendation");
    }

    [RelayCommand]
    private void NewProject()
    {
        Session.ClearActiveCase();
        Session.Input = new WellInput { Engineer = Session.Input.Engineer };
        Session.Recommendation = null; Session.Selected = null; Session.Explanation = null; Session.Schematic = null; Session.Efficiency = null;
        Session.ProjectId = null; Session.Revision = 1; CurrentStage = 0; Issues.Clear(); Message = "New blank project.";
    }
}
