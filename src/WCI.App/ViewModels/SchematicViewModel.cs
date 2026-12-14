using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using WCI.App.Services;
using WCI.Schematics;

namespace WCI.App.ViewModels;

public sealed partial class LayerToggle : ObservableObject
{
    private readonly Action<string, bool> _cb;
    public string Name { get; }
    [ObservableProperty] private bool _isVisible;
    public LayerToggle(string n, bool visible, Action<string, bool> cb) { Name = n; _isVisible = visible; _cb = cb; }
    partial void OnIsVisibleChanged(bool value) => _cb(Name, value);
}

public sealed partial class SchematicViewModel : ObservableObject
{
    public ProjectSession Session { get; }
    public ObservableCollection<LayerToggle> Layers { get; } = new();
    public ObservableCollection<EditableComponent> Components { get; } = new();
    public ISet<string> Hidden { get; } = new HashSet<string>();
    [ObservableProperty] private int _version;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ZoomPercent))]
    private double _zoom = 0.9;
    [ObservableProperty] private string _issues = "";
    [ObservableProperty] private bool _showCrosshair = true;

    public string ZoomPercent => $"{Math.Round(Zoom * 100):0}%";

    public SchematicViewModel(ProjectSession s)
    {
        Session = s;
        s.CaseLoaded += _ => { Hidden.Clear(); Issues = ""; };
        s.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ProjectSession.Schematic)) Reload(); };
        Reload();
    }

    private void Reload()
    {
        Layers.Clear(); Components.Clear();
        var m = Session.Schematic;
        if (m == null) { Version++; return; }
        foreach (var l in m.Layers)
            Layers.Add(new LayerToggle(l, !Hidden.Contains(l), (n, v) => { if (v) Hidden.Remove(n); else Hidden.Add(n); Version++; }));
        foreach (var c in m.Components)
            Components.Add(new EditableComponent { Key = c.Key, Label = c.Label, DepthFt = c.DepthFt, IsDefault = c.IsDefault });
        Version++;
    }

    [RelayCommand]
    private void ShowAllLayers()
    {
        foreach (var l in Layers) l.IsVisible = true;
        Session.Notify("All schematic layers visible.", ToastKind.Info);
    }

    [RelayCommand]
    private void HideAllLayers()
    {
        foreach (var l in Layers) l.IsVisible = false;
        Session.Notify("All schematic layers hidden.", ToastKind.Info);
    }

    [RelayCommand] private void ZoomIn() => Zoom = Math.Min(3.0, Math.Round(Zoom + 0.15, 2));
    [RelayCommand] private void ZoomOut() => Zoom = Math.Max(0.3, Math.Round(Zoom - 0.15, 2));

    [RelayCommand]
    private void ApplyEdits()
    {
        var input = Session.Input; var msgs = new List<string>();
        int n = Math.Clamp(input.ZoneCount, 1, 4);
        foreach (var c in Components)
        {
            Session.Overrides[c.Key] = c.DepthFt;
            if (c.Key.StartsWith("packer") && int.TryParse(c.Key[6..], out int zi) && zi < n && input.Zones[zi].TopFt is double top && c.DepthFt >= top)
                msgs.Add($"{c.Label}: {c.DepthFt:0} ft is not above the zone top ({top:0} ft).");
            if (input.MdFt is double md && c.DepthFt > md) msgs.Add($"{c.Label}: below measured depth.");
        }
        Issues = msgs.Count == 0 ? "Geometry checks passed (depth ordering only; no equipment ratings are evaluated)." : string.Join("\n", msgs);
        Session.RebuildSchematic();
        Session.Notify(msgs.Count == 0 ? "Applied schematic depth edits." : $"Applied edits with {msgs.Count} depth warning(s).",
            msgs.Count == 0 ? ToastKind.Success : ToastKind.Warning);
    }

    [RelayCommand]
    private void ResetEdits()
    {
        Session.Overrides.Clear();
        Session.RebuildSchematic();
        Issues = "";
        Session.Notify("Reset schematic component depths to defaults.", ToastKind.Info);
    }

    [RelayCommand] private void Fit() => Zoom = 0.9;

    [RelayCommand]
    private void CopyPng()
    {
        if (Session.Schematic == null) return;
        var png = SchematicDrawing.ToPng(Session.Schematic, Hidden, 2.5);
        Clipboard.SetImage(SchematicDrawing.ToBitmap(png));
        Session.Notify("Copied high-res schematic PNG to clipboard.", ToastKind.Success);
    }

    [RelayCommand]
    private void ExportSvg()
    {
        if (Session.Schematic == null) return;
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "SVG|*.svg", FileName = $"{well}-completion-schematic.svg" };
        if (d.ShowDialog() == true)
        {
            File.WriteAllText(d.FileName, SvgExporter.ToSvg(Session.Schematic, Hidden));
            Session.Notify($"Exported SVG schematic: {Path.GetFileName(d.FileName)}", ToastKind.Success);
        }
    }

    [RelayCommand]
    private void ExportPng()
    {
        if (Session.Schematic == null) return;
        string well = AppPaths.SanitizeFileName(Session.Input.WellName);
        var d = new SaveFileDialog { Filter = "PNG|*.png", FileName = $"{well}-completion-schematic.png" };
        if (d.ShowDialog() == true)
        {
            File.WriteAllBytes(d.FileName, SchematicDrawing.ToPng(Session.Schematic, Hidden, 3));
            Session.Notify($"Exported high-res PNG schematic: {Path.GetFileName(d.FileName)}", ToastKind.Success);
        }
    }
}
