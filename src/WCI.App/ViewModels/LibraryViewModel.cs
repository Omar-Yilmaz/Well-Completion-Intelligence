using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WCI.App.Services;
using WCI.Core;

namespace WCI.App.ViewModels;

public sealed partial class LibraryViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    public ObservableCollection<CompletionOption> Options { get; } = new();
    public ObservableCollection<EquipmentDef> Equipment { get; } = new();
    public ObservableCollection<string> Advantages { get; } = new();
    public ObservableCollection<string> Limitations { get; } = new();
    public ObservableCollection<string> EquipmentTags { get; } = new();
    public string[] LayerFilters { get; } = { "All", "Interface", "Flow", "Zonal", "Perforation" };

    [ObservableProperty] private string _search = "";
    [ObservableProperty] private string _selectedLayer = "All";
    [ObservableProperty] private CompletionOption? _selectedOption;
    [ObservableProperty] private string _detailTitle = "Select a completion method";
    [ObservableProperty] private string _detailCitation = "";
    [ObservableProperty] private string _detailDescription = "Choose any completion option on the left to view its engineering datasheet, advantages, limitations, and required equipment.";

    public LibraryViewModel(ProjectSession s)
    {
        Session = s;
        Filter();
        SelectedOption = Options.FirstOrDefault();
    }

    partial void OnSearchChanged(string value) => Filter();
    partial void OnSelectedLayerChanged(string value) => Filter();

    [RelayCommand]
    private void SetLayer(string? layer)
    {
        if (!string.IsNullOrWhiteSpace(layer)) SelectedLayer = layer;
    }

    partial void OnSelectedOptionChanged(CompletionOption? value)
    {
        Advantages.Clear();
        Limitations.Clear();
        EquipmentTags.Clear();
        if (value == null)
        {
            DetailTitle = "Select a completion method";
            DetailCitation = "";
            DetailDescription = "Choose any completion option on the left to inspect its CH2 engineering datasheet.";
            return;
        }
        DetailTitle = value.Name;
        DetailCitation = $"CH2 PDF p.{value.Pages}{(string.IsNullOrWhiteSpace(value.Figure) ? "" : $"  •  Figure {value.Figure}")}  •  Layer: {value.Layer}";
        DetailDescription = value.Description;
        foreach (var a in value.Advantages) Advantages.Add(a);
        foreach (var l in value.Limitations) Limitations.Add(l);
        foreach (var id in value.EquipmentIds)
            EquipmentTags.Add(Session.Knowledge.Equipment.FirstOrDefault(e => e.Id == id)?.Name ?? id);
    }

    private void Filter()
    {
        string q = Search.Trim().ToLowerInvariant();
        Options.Clear();
        foreach (var o in Session.Knowledge.Options)
        {
            bool layerOk = SelectedLayer == "All" || o.Layer.ToString().Equals(SelectedLayer, StringComparison.OrdinalIgnoreCase);
            bool textOk = q == "" || (o.Name + o.Description + o.Pages + o.Figure).ToLowerInvariant().Contains(q);
            if (layerOk && textOk) Options.Add(o);
        }

        Equipment.Clear();
        foreach (var e in Session.Knowledge.Equipment.Where(e => q == "" || (e.Name + e.Purpose + e.Category).ToLowerInvariant().Contains(q)))
            Equipment.Add(e);
    }
}
