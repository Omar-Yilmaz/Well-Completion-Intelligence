using System.Windows.Controls;
using System.Windows.Input;
using WCI.App.ViewModels;

namespace WCI.App.Views;

public partial class SchematicView : UserControl
{
    public SchematicView() { InitializeComponent(); }

    private void CanvasScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        if (DataContext is not SchematicViewModel vm) return;
        double delta = e.Delta > 0 ? 0.12 : -0.12;
        vm.Zoom = Math.Clamp(Math.Round(vm.Zoom + delta, 2), 0.3, 3.0);
        e.Handled = true;
    }
}
