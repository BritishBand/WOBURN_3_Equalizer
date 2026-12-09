using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WoburnEQ;

public partial class MainWindow : Window
{
    private static readonly Brush ConnectedBrush = new SolidColorBrush(Color.FromRgb(0x44, 0xBB, 0x44));
    private static readonly Brush DisconnectedBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x44, 0x44));

    private readonly BleService _ble;
    private bool _suppressEvents;

    public MainWindow(BleService ble)
    {
        InitializeComponent();
        _ble = ble;
        _ble.EqChanged += OnEqChanged;
        _ble.VolumeChanged += OnVolumeChanged;
        _ble.StatusUpdated += OnStatusUpdated;
        _ble.ConnectionChanged += OnConnectionChanged;
        IsVisibleChanged += OnIsVisibleChanged;
        Closed += OnClosed;

        if (_ble.IsConnected)
            OnConnectionChanged(true);

        BassSlider.PreviewMouseWheel += Slider_MouseWheel;
        TrebleSlider.PreviewMouseWheel += Slider_MouseWheel;
        VolumeSlider.PreviewMouseWheel += Slider_MouseWheel;
    }

    // Connects if needed and pulls current values; safe to fire and forget.
    public async Task RefreshAsync()
    {
        try
        {
            await _ble.RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // Values may have been changed with the speaker's own knobs since the last open.
        if (e.NewValue is true)
            _ = RefreshAsync();
    }

    private void OnConnectionChanged(bool connected)
    {
        Dispatcher.Invoke(() =>
        {
            StatusDot.Fill = connected ? ConnectedBrush : DisconnectedBrush;
            // On disconnect keep the text — it usually holds the error that caused it.
            if (connected)
                StatusText.Text = "Connected";
        });
    }

    private void OnEqChanged(int bass, int treble)
    {
        Dispatcher.Invoke(() =>
        {
            _suppressEvents = true;
            BassSlider.Value = bass;
            TrebleSlider.Value = treble;
            BassValue.Text = bass.ToString();
            TrebleValue.Text = treble.ToString();
            _suppressEvents = false;
        });
    }

    private void OnVolumeChanged(int volume)
    {
        Dispatcher.Invoke(() =>
        {
            _suppressEvents = true;
            VolumeSlider.Value = volume;
            VolumeValue.Text = volume.ToString();
            _suppressEvents = false;
        });
    }

    private async void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        var val = (int)e.NewValue;
        VolumeValue.Text = val.ToString();
        if (_suppressEvents) return;

        try
        {
            await _ble.WriteVolumeAsync(val);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Vol write: {ex.Message}";
        }
    }

    private async void BassSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        var val = (int)e.NewValue;
        BassValue.Text = val.ToString();
        if (_suppressEvents) return;

        try
        {
            await _ble.WriteEqAsync(val, (int)TrebleSlider.Value);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"EQ write: {ex.Message}";
        }
    }

    private async void TrebleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        var val = (int)e.NewValue;
        TrebleValue.Text = val.ToString();
        if (_suppressEvents) return;

        try
        {
            await _ble.WriteEqAsync((int)BassSlider.Value, val);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"EQ write: {ex.Message}";
        }
    }

    private void Slider_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        var slider = (Slider)sender;
        slider.Value += e.Delta > 0 ? 1 : -1;
        e.Handled = true;
    }

    private void OnStatusUpdated(string status)
    {
        Dispatcher.Invoke(() => StatusText.Text = status);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _ble.EqChanged -= OnEqChanged;
        _ble.VolumeChanged -= OnVolumeChanged;
        _ble.StatusUpdated -= OnStatusUpdated;
        _ble.ConnectionChanged -= OnConnectionChanged;
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        Hide();
    }
}
