using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using WCI.App.Services;
using WCI.Calculations;
using WCI.Core;
using WCI.Data;

namespace WCI.App.ViewModels;

public sealed partial class ProjectsViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    private readonly ProjectRepository _repo;
    private List<ProjectEntity> _all = new();
    public ObservableCollection<ProjectEntity> Projects { get; } = new();
    [ObservableProperty] private ProjectEntity? _selected;
    [ObservableProperty] private string _projectName = "";
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _message = "";

    public ProjectsViewModel(ProjectSession s, ProjectRepository r) { Session = s; _repo = r; Refresh(); }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    public void Refresh()
    {
        _all = _repo.List().ToList();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string q = SearchText.Trim().ToLowerInvariant();
        Projects.Clear();
        foreach (var p in _all)
        {
            if (q == "" || $"{p.Name} {p.WellName} {p.Field}".ToLowerInvariant().Contains(q))
                Projects.Add(p);
        }
    }

    [RelayCommand]
    private void Save()
    {
        var e = _repo.Save(Session.ProjectId, ProjectName, Session.Input, Session.Recommendation?.Primary, Session.Efficiency, Session.Overrides);
        Session.ProjectId = e.Id; Session.Revision = e.Revision; Session.LastSaved = e.UpdatedUtc.ToLocalTime();
        ProjectName = e.Name;
        Message = $"Saved '{e.Name}' (revision {e.Revision}).";
        Session.Notify(Message, ToastKind.Success);
        Refresh();
    }

    [RelayCommand]
    private void SaveAsNew() { Session.ProjectId = null; Session.Revision = 1; Save(); }

    [RelayCommand]
    private void Open()
    {
        if (Selected == null) return;
        var input = ProjectRepository.Deserialize<WellInput>(Selected.InputJson);
        if (input == null) { Message = "Project data could not be read."; return; }
        Session.ClearActiveCase();
        Session.Input = input;
        Session.Efficiency = ProjectRepository.Deserialize<EfficiencyResult>(Selected.CalcJson);
        Session.Analyze();
        var ov = ProjectRepository.Deserialize<Dictionary<string, double>>(Selected.OverridesJson);
        if (ov != null) { Session.Overrides = ov; Session.RebuildSchematic(); }
        Session.ProjectId = Selected.Id; Session.Revision = Selected.Revision; Session.LastSaved = Selected.UpdatedUtc.ToLocalTime();
        ProjectName = Selected.Name;
        Message = $"Opened '{Selected.Name}'.";
        Session.Notify(Message, ToastKind.Success);
        Session.Navigate("dashboard");
    }

    [RelayCommand]
    private void ExportJson()
    {
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "WCI Project (*.wci.json)|*.wci.json|JSON (*.json)|*.json", FileName = $"{well}.wci.json" };
        if (d.ShowDialog() != true) return;
        var bundle = new ProjectExportBundle
        {
            ProjectName = string.IsNullOrWhiteSpace(ProjectName) ? Session.Input.ProjectName : ProjectName,
            Input = Session.Input,
            Efficiency = Session.Efficiency,
            Overrides = new Dictionary<string, double>(Session.Overrides)
        };
        File.WriteAllText(d.FileName, JsonSerializer.Serialize(bundle, new JsonSerializerOptions { WriteIndented = true }));
        Message = $"Exported portable project JSON: {Path.GetFileName(d.FileName)}";
        Session.Notify(Message, ToastKind.Success);
    }

    [RelayCommand]
    private void ImportJson()
    {
        var d = new OpenFileDialog { Filter = "WCI Project (*.wci.json;*.json)|*.wci.json;*.json", Title = "Import WCI Well Project" };
        if (d.ShowDialog() != true) return;
        try
        {
            var bundle = JsonSerializer.Deserialize<ProjectExportBundle>(File.ReadAllText(d.FileName));
            if (bundle?.Input == null) { Message = "Invalid project JSON file."; return; }
            Session.ClearActiveCase();
            Session.Input = bundle.Input;
            Session.Efficiency = bundle.Efficiency;
            Session.Analyze();
            if (bundle.Overrides != null && bundle.Overrides.Count > 0)
            {
                Session.Overrides = new Dictionary<string, double>(bundle.Overrides);
                Session.RebuildSchematic();
            }
            Session.ProjectId = null;
            Session.Revision = 1;
            ProjectName = string.IsNullOrWhiteSpace(bundle.ProjectName) ? bundle.Input.WellName : bundle.ProjectName;
            Message = $"Imported '{ProjectName}' from {Path.GetFileName(d.FileName)}.";
            Session.Notify(Message, ToastKind.Success);
            Session.Navigate("dashboard");
        }
        catch (Exception ex)
        {
            Message = $"Import failed: {ex.Message}";
            Session.Notify("Could not import project JSON.", ToastKind.Warning);
        }
    }

    [RelayCommand]
    private void Duplicate()
    {
        if (Selected == null) return;
        _repo.Duplicate(Selected.Id);
        Refresh();
        Message = $"Duplicated '{Selected.Name}'.";
        Session.Notify(Message, ToastKind.Info);
    }

    [RelayCommand]
    private void Delete()
    {
        if (Selected == null) return;
        var res = MessageBox.Show(
            $"Delete saved project '{Selected.Name}' (Well: {Selected.WellName})? This cannot be undone.",
            "Confirm Project Deletion",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (res != MessageBoxResult.Yes) return;
        string name = Selected.Name;
        _repo.Delete(Selected.Id);
        Refresh();
        Message = $"Deleted '{name}'.";
        Session.Notify(Message, ToastKind.Warning);
    }
}
