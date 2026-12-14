using System.IO;
using System.Windows;
using System.Windows.Markup;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using WCI.App.Services;
using WCI.App.ViewModels;
using WCI.Core;
using WCI.Data;

namespace WCI.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Prevent WPF from overwriting user's decimal point (e.g. "2902.") mid-keystroke and enforce '.' decimal separator
        FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = false;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("en-US")));

        base.OnStartup(e);
        AppPaths.Ensure();
        Log.Logger = new LoggerConfiguration().MinimumLevel.Information()
            .WriteTo.File(Path.Combine(AppPaths.Logs, "wci-.log"), rollingInterval: RollingInterval.Day).CreateLogger();
        DispatcherUnhandledException += (_, a) =>
        {
            Log.Error(a.Exception, "Unhandled UI exception");
            MessageBox.Show(a.Exception.Message, "Well Completion Intelligence", MessageBoxButton.OK, MessageBoxImage.Error);
            a.Handled = true;
        };

        var sc = new ServiceCollection();
        var knowledge = DbKnowledge.Load(AppPaths.Db);
        var settings = AppSettings.Load();
        sc.AddSingleton<IKnowledgeSource>(knowledge);
        sc.AddSingleton(settings);
        sc.AddSingleton(new ProjectRepository(AppPaths.Db));
        sc.AddSingleton<ProjectSession>();
        foreach (var t in new[]
                 {
                     typeof(DashboardViewModel), typeof(WizardViewModel), typeof(RecommendationViewModel),
                     typeof(ComparisonViewModel), typeof(SchematicViewModel), typeof(EfficiencyViewModel),
                     typeof(LibraryViewModel), typeof(ReportsViewModel), typeof(ProjectsViewModel),
                     typeof(SettingsViewModel), typeof(MainViewModel)
                 })
            sc.AddSingleton(t);
        Services = sc.BuildServiceProvider();

        ThemeService.Apply(settings.Dark);
        var session = Services.GetRequiredService<ProjectSession>();
        // Pre-load the flagship Kirkuk Avanah Dome ready case so the dashboard & schematic open populated
        if (ReadyCases.All.Count > 0)
        {
            session.LoadCase(ReadyCases.All[0]);
            if (!string.IsNullOrWhiteSpace(settings.Engineer)) session.Input.Engineer = settings.Engineer;
        }
        else
        {
            session.Input.Engineer = settings.Engineer;
        }

        var win = new MainWindow { DataContext = Services.GetRequiredService<MainViewModel>() };
        win.Show();
        Log.Information("Started with {Rules} rules, {Options} options, {Cases} ready cases", knowledge.Rules.Count, knowledge.Options.Count, ReadyCases.All.Count);
    }

    protected override void OnExit(ExitEventArgs e) { Log.CloseAndFlush(); base.OnExit(e); }
}

public static class ThemeService
{
    public static bool IsDark { get; private set; } = true;
    public static event Action<bool>? ThemeChanged;

    public static void Apply(bool dark)
    {
        IsDark = dark;
        var d = Application.Current.Resources.MergedDictionaries;
        if (d.Count > 0)
            d[0] = new ResourceDictionary { Source = new Uri(dark ? "Themes/Dark.xaml" : "Themes/Light.xaml", UriKind.Relative) };
        ThemeChanged?.Invoke(dark);
    }
}
