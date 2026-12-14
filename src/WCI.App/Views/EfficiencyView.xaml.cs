using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using WCI.App.Services;
using WCI.App.ViewModels;

namespace WCI.App.Views;

public partial class EfficiencyView : UserControl
{
    private static readonly Duration PlotAnimDuration = new(TimeSpan.FromMilliseconds(180));
    private static readonly CubicEase PlotEase = new() { EasingMode = EasingMode.EaseOut };

    public EfficiencyView() { InitializeComponent(); }

    private void AnimatePlotSwitch_Click(object sender, RoutedEventArgs e)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        PlotStage.BeginAnimation(OpacityProperty, new DoubleAnimation(0.55, 1.0, PlotAnimDuration) { EasingFunction = PlotEase }, HandoffBehavior.SnapshotAndReplace);
        PlotStageSlide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, PlotAnimDuration) { EasingFunction = PlotEase }, HandoffBehavior.SnapshotAndReplace);
    }

    private void ExportActivePlot_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EfficiencyViewModel vm) return;
        FrameworkElement target = vm.ActivePlotIndex switch
        {
            1 => PressurePlot,
            2 => IprPlot,
            _ => SensitivityPlot
        };
        string suffix = vm.ActivePlotIndex switch
        {
            1 => "radial-pressure-funnel",
            2 => "darcy-ipr-curve",
            _ => "skin-sensitivity"
        };
        string well = AppPaths.SanitizeFileName(vm.Session.Input.WellName);
        var dlg = new SaveFileDialog { Filter = "PNG Image|*.png", FileName = $"{well}-{suffix}.png" };
        if (dlg.ShowDialog() != true) return;

        File.WriteAllBytes(dlg.FileName, ChartExporter.RenderToPng(target, 2.0));
        vm.Session.Notify($"Exported chart PNG: {Path.GetFileName(dlg.FileName)}", ToastKind.Success);
    }
}
