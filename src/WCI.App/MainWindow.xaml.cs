using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WCI.App.Services;
using WCI.App.ViewModels;

namespace WCI.App;

public partial class MainWindow : Window
{
    private static readonly Duration TransitionDuration = new(TimeSpan.FromMilliseconds(160));
    private static readonly Duration ToastDuration = new(TimeSpan.FromMilliseconds(190));
    private static readonly CubicEase TransitionEase = new() { EasingMode = EasingMode.EaseOut };
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(3.2) };
    private ProjectSession? _session;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        _toastTimer.Tick += (_, _) => HideToast();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is INotifyPropertyChanged oldVm) oldVm.PropertyChanged -= OnVmPropertyChanged;
        if (_session != null) _session.ToastRequested -= OnToastRequested;

        if (e.NewValue is INotifyPropertyChanged newVm) newVm.PropertyChanged += OnVmPropertyChanged;
        if (e.NewValue is MainViewModel mvm)
        {
            _session = mvm.Session;
            _session.ToastRequested += OnToastRequested;
        }
    }

    private void OnToastRequested(ToastMessage msg)
    {
        Dispatcher.Invoke(() =>
        {
            _toastTimer.Stop();
            ToastText.Text = msg.Text;

            string brushKey = msg.Kind switch
            {
                ToastKind.Success => "GoodBrush",
                ToastKind.Warning => "WarnBrush",
                _ => "AccentBrush"
            };
            if (TryFindResource(brushKey) is Brush b)
            {
                ToastHost.BorderBrush = b;
                ToastAccentDot.Background = b;
            }

            ToastHost.Visibility = Visibility.Visible;
            if (!SystemParameters.ClientAreaAnimation)
            {
                ToastHost.Opacity = 1.0;
                ToastSlideTransform.Y = 0;
            }
            else
            {
                ToastHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, ToastDuration) { EasingFunction = TransitionEase }, HandoffBehavior.SnapshotAndReplace);
                ToastSlideTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, ToastDuration) { EasingFunction = TransitionEase }, HandoffBehavior.SnapshotAndReplace);
            }
            _toastTimer.Start();
        });
    }

    private void HideToast()
    {
        _toastTimer.Stop();
        if (!SystemParameters.ClientAreaAnimation)
        {
            ToastHost.Opacity = 0;
            ToastHost.Visibility = Visibility.Collapsed;
            return;
        }
        var fadeOut = new DoubleAnimation(0.0, ToastDuration) { EasingFunction = TransitionEase };
        fadeOut.Completed += (_, _) => { if (ToastHost.Opacity <= 0.02) ToastHost.Visibility = Visibility.Collapsed; };
        ToastHost.BeginAnimation(OpacityProperty, fadeOut, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.Current)) return;

        // Honor OS reduced-motion preference (Motion Director contract)
        if (!SystemParameters.ClientAreaAnimation)
        {
            MainContentHost.BeginAnimation(OpacityProperty, null);
            ViewSlideTransform.BeginAnimation(TranslateTransform.YProperty, null);
            MainContentHost.Opacity = 1.0;
            ViewSlideTransform.Y = 0;
            return;
        }

        // Interruptible 160ms ease-out view transition (SnapshotAndReplace settles cleanly on rapid clicks)
        MainContentHost.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0.84, 1.0, TransitionDuration) { EasingFunction = TransitionEase },
            HandoffBehavior.SnapshotAndReplace);
        ViewSlideTransform.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(6, 0, TransitionDuration) { EasingFunction = TransitionEase },
            HandoffBehavior.SnapshotAndReplace);
    }
}
