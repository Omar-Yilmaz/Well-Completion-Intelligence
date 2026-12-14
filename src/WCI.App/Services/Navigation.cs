namespace WCI.App.Services;

public sealed partial class ProjectSession
{
    /// <summary>Keys: dashboard, wizard, recommendation, comparison, schematic, efficiency, library, reports, projects, settings.</summary>
    public event Action<string>? NavigateRequested;
    public void Navigate(string key) => NavigateRequested?.Invoke(key);
}
