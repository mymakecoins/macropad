using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MacroPad.Infrastructure.Desktop.ViewModels;
using MacroPad.Infrastructure.Platform;

namespace MacroPad.Infrastructure.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly ServerStatusViewModel? _statusVm;
    private readonly PairingSessionViewModel? _pairingVm;
    private readonly DeviceManagerViewModel? _deviceVm;
    private readonly AutostartViewModel? _autostartVm;
    private readonly BackupViewModel? _backupVm;
    private readonly WaylandWarningViewModel? _waylandVm;

    private readonly DispatcherTimer? _countdownTimer;

    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(
        ServerStatusViewModel statusVm,
        PairingSessionViewModel pairingVm,
        DeviceManagerViewModel deviceVm,
        AutostartViewModel autostartVm,
        BackupViewModel backupVm,
        WaylandWarningViewModel waylandVm) : this()
    {
        _statusVm = statusVm;
        _pairingVm = pairingVm;
        _deviceVm = deviceVm;
        _autostartVm = autostartVm;
        _backupVm = backupVm;
        _waylandVm = waylandVm;

        _countdownTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _countdownTimer.Tick += OnCountdownTick;

        UpdateUiState();
        _ = LoadDevicesAsync();
    }

    private void UpdateUiState()
    {
        if (_statusVm is not null)
        {
            var txtStatus = this.FindControl<TextBlock>("txtStatus");
            var txtServerUrl = this.FindControl<TextBlock>("txtServerUrl");
            var txtSessionType = this.FindControl<TextBlock>("txtSessionType");

            if (txtStatus is not null) txtStatus.Text = $"Status: {(_statusVm.IsRunning ? "Executando" : "Parado")}";
            if (txtServerUrl is not null) txtServerUrl.Text = $"URL: {_statusVm.ServerUrl}";
            if (txtSessionType is not null) txtSessionType.Text = $"Sessão: {_statusVm.SessionType}";
        }

        if (_waylandVm is not null)
        {
            var waylandBanner = this.FindControl<Border>("WaylandWarningBanner");
            if (waylandBanner is not null)
            {
                waylandBanner.IsVisible = _waylandVm.IsWayland;
            }
        }

        if (_autostartVm is not null)
        {
            var chkAutostart = this.FindControl<CheckBox>("ChkAutostart");
            if (chkAutostart is not null)
            {
                chkAutostart.IsChecked = _autostartVm.IsEnabled;
            }
        }
    }

    private async Task LoadDevicesAsync()
    {
        if (_deviceVm is null) return;
        await _deviceVm.LoadDevicesAsync(CancellationToken.None);

        var lstDevices = this.FindControl<ListBox>("LstDevices");
        if (lstDevices is null) return;

        lstDevices.ItemsSource = _deviceVm.Devices.Select(d => new TextBlock
        {
            Text = $"{d.Name} | ID: {d.Id} | Criado: {d.CreatedAtUtc:yyyy-MM-dd HH:mm} | Status: {(d.IsRevoked ? "Revogado" : "Ativo")}",
            Margin = new Avalonia.Thickness(8)
        }).ToList();
    }

    private async void OnStartPairingClicked(object? sender, RoutedEventArgs e)
    {
        if (_pairingVm is null) return;

        var serverUrl = _statusVm?.ServerUrl ?? "http://127.0.0.1:5000";
        await _pairingVm.StartSessionAsync(serverUrl, CancellationToken.None);

        var pairingPanel = this.FindControl<Border>("PairingPanel");
        var qrRenderer = this.FindControl<QrCodeControl>("QrCodeRenderer");
        var txtPin = this.FindControl<TextBlock>("TxtPin");
        var txtRemaining = this.FindControl<TextBlock>("TxtRemainingTime");

        if (pairingPanel is not null) pairingPanel.IsVisible = _pairingVm.HasActiveSession;
        if (qrRenderer is not null && _pairingVm.QrCodeMatrix is not null) qrRenderer.Matrix = _pairingVm.QrCodeMatrix;
        if (txtPin is not null) txtPin.Text = _pairingVm.Pin;
        if (txtRemaining is not null) txtRemaining.Text = $"{_pairingVm.RemainingSeconds} seg";

        _countdownTimer?.Start();
    }

    private void OnCountdownTick(object? sender, EventArgs e)
    {
        if (_pairingVm is null) return;
        _pairingVm.TickSecond();

        var txtRemaining = this.FindControl<TextBlock>("TxtRemainingTime");
        var pairingPanel = this.FindControl<Border>("PairingPanel");

        if (txtRemaining is not null) txtRemaining.Text = $"{_pairingVm.RemainingSeconds} seg";

        if (!_pairingVm.HasActiveSession)
        {
            _countdownTimer?.Stop();
            if (pairingPanel is not null) pairingPanel.IsVisible = false;
        }
    }

    private async void OnAutostartToggled(object? sender, RoutedEventArgs e)
    {
        if (_autostartVm is null) return;
        await _autostartVm.ToggleAutostartAsync();
        UpdateUiState();
    }

    private async void OnCreateBackupClicked(object? sender, RoutedEventArgs e)
    {
        if (_backupVm is null) return;
        var txtResult = this.FindControl<TextBlock>("TxtBackupResult");

        try
        {
            await _backupVm.TriggerBackupAsync(null, CancellationToken.None);
            if (txtResult is not null)
            {
                txtResult.Text = $"Backup criado com sucesso em:\n{_backupVm.LastBackupPath}";
            }
        }
        catch (Exception ex)
        {
            if (txtResult is not null)
            {
                txtResult.Text = $"Erro ao gerar backup: {ex.Message}";
            }
        }
    }

    private void OnRefreshClicked(object? sender, RoutedEventArgs e)
    {
        UpdateUiState();
        _ = LoadDevicesAsync();
    }
}
