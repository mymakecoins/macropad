using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MacroPadServer.Controls;
using MacroPadServer.Services;

namespace MacroPadServer.Views;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly ConnectionManager _connectionManager;
    private readonly NetworkInfoService _networkInfoService;
    private readonly WindowManagerService _windowManager;
    
    private int _connectedClientsCount;
    private string _status = "connected";

    public int ConnectedClientsCount
    {
        get => _connectedClientsCount;
        set
        {
            _connectedClientsCount = value;
            OnPropertyChanged(nameof(ConnectedClientsCount));
            UpdateUI();
        }
    }

    public string Status
    {
        get => _status;
        set
        {
            _status = value;
            OnPropertyChanged(nameof(Status));
            UpdateUI();
        }
    }

    public MainWindow(ConnectionManager connectionManager, NetworkInfoService networkInfoService, WindowManagerService windowManager)
    {
        InitializeComponent();
        
        _connectionManager = connectionManager;
        _networkInfoService = networkInfoService;
        _windowManager = windowManager;

        DataContext = this;
        
        // Configurar eventos dos botões
        QRCodeButton.Click += OnQRCodeButtonClick;
        NetworkInfoButton.Click += OnNetworkInfoButtonClick;
        SettingsButton.Click += OnSettingsButtonClick;
        QuitButton.Click += OnQuitButtonClick;

        // Atualizar status periodicamente
        var timer = new System.Timers.Timer(1000); // Atualizar a cada segundo
        timer.Elapsed += (s, e) =>
        {
            try
            {
                UpdateStatus();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao atualizar status: {ex.Message}");
            }
        };
        timer.Start();
        
        // Limpar timer quando janela fechar
        this.Closed += (s, e) =>
        {
            timer?.Stop();
            timer?.Dispose();
        };

        UpdateStatus();
    }

    private void UpdateStatus()
    {
        try
        {
            // Atualizar na thread UI
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    ConnectedClientsCount = _connectionManager.TotalConnectedClients;
                    Status = ConnectedClientsCount > 0 ? "connected" : "disconnected";
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erro ao atualizar status na UI: {ex.Message}");
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar status: {ex.Message}");
        }
    }

    private void UpdateUI()
    {
        try
        {
            ClientsCountText.Text = $"{ConnectedClientsCount} cliente{(ConnectedClientsCount != 1 ? "s" : "")} conectado{(ConnectedClientsCount != 1 ? "s" : "")}";
            StatusIndicator.Status = Status;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar UI: {ex.Message}");
        }
    }

    private void OnQRCodeButtonClick(object? sender, RoutedEventArgs e)
    {
        _windowManager.ShowQRCodeWindow();
    }

    private void OnNetworkInfoButtonClick(object? sender, RoutedEventArgs e)
    {
        _windowManager.ShowNetworkInfoWindow();
    }

    private void OnSettingsButtonClick(object? sender, RoutedEventArgs e)
    {
        _windowManager.ShowSettingsWindow();
    }

    private void OnQuitButtonClick(object? sender, RoutedEventArgs e)
    {
        Close();
        // O Worker Service continuará rodando em background
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

