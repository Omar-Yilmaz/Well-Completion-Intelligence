using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WCI.App.Services;

namespace WCI.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _s;
    private readonly ProjectSession _session;
    private bool _syncingTheme;

    [ObservableProperty] private bool _dark;
    [ObservableProperty] private string _engineer;
    [ObservableProperty] private string _company;
    [ObservableProperty] private string _statusMessage = "";
    public string UnitsNote => "All core calculations use oilfield units (psi, ft, md, cp, STB/D, RB/STB, in). Use the quick converter below when working from SI / metric field reports.";

    // Quick Oilfield <-> SI Engineering Unit Converter
    public string[] ConversionTypes { get; } =
    {
        "Depth / Length (ft → m)",
        "Depth / Length (m → ft)",
        "Pressure (psi → bar & kPa)",
        "Pressure (bar → psi)",
        "Oil Rate (STB/D → m³/d)",
        "Oil Rate (m³/d → STB/D)",
        "Pipe Diameter (in → mm)",
        "Temperature (°F → °C)",
        "Temperature (°C → °F)"
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConvertedOutput))]
    private string _selectedConversion = "Depth / Length (ft → m)";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConvertedOutput))]
    private double _converterInput = 4950;

    public string ConvertedOutput => SelectedConversion switch
    {
        "Depth / Length (ft → m)" => $"{ConverterInput * 0.3048:0.###} m",
        "Depth / Length (m → ft)" => $"{ConverterInput / 0.3048:0.###} ft",
        "Pressure (psi → bar & kPa)" => $"{ConverterInput * 0.0689476:0.###} bar  ({ConverterInput * 6.89476:0.#} kPa)",
        "Pressure (bar → psi)" => $"{ConverterInput / 0.0689476:0.##} psi",
        "Oil Rate (STB/D → m³/d)" => $"{ConverterInput * 0.158987:0.##} m³/d",
        "Oil Rate (m³/d → STB/D)" => $"{ConverterInput / 0.158987:0.##} STB/D",
        "Pipe Diameter (in → mm)" => $"{ConverterInput * 25.4:0.##} mm",
        "Temperature (°F → °C)" => $"{(ConverterInput - 32.0) * 5.0 / 9.0:0.##} °C",
        "Temperature (°C → °F)" => $"{ConverterInput * 9.0 / 5.0 + 32.0:0.##} °F",
        _ => "-"
    };

    public SettingsViewModel(AppSettings s, ProjectSession session)
    {
        _s = s; _session = session;
        _dark = s.Dark; _engineer = s.Engineer; _company = s.Company;
        ThemeService.ThemeChanged += OnExternalThemeChanged;
    }

    private void OnExternalThemeChanged(bool isDark)
    {
        if (Dark == isDark) return;
        _syncingTheme = true;
        Dark = isDark;
        _syncingTheme = false;
    }

    partial void OnDarkChanged(bool value)
    {
        if (_syncingTheme) return;
        _s.Dark = value;
        ThemeService.Apply(value);
        _s.Save();
    }

    [RelayCommand]
    private void Save()
    {
        _s.Engineer = Engineer;
        _s.Company = Company;
        _s.Save();
        if (string.IsNullOrWhiteSpace(_session.Input.Engineer)) _session.Input.Engineer = Engineer;
        _session.NotifyDefaultsUpdated();
        StatusMessage = "Defaults saved.";
        _session.Notify("Saved engineering & report defaults.", ToastKind.Success);
    }
}
