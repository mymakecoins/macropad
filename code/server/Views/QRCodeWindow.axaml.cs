using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using MacroPadServer.Models;
using MacroPadServer.Services;
using MacroPadServer.Utils;

namespace MacroPadServer.Views;

public partial class QRCodeWindow : Window
{
    private readonly IQrCodeService _qrCodeService;
    private readonly NetworkInfoService _networkInfoService;
    private readonly WindowManagerService _windowManager;
    private readonly System.Timers.Timer _updateTimer;
    private DateTime _qrCodeExpiration;

    public QRCodeWindow(IQrCodeService qrCodeService, NetworkInfoService networkInfoService, WindowManagerService windowManager)
    {
        InitializeComponent();
        
        _qrCodeService = qrCodeService;
        _networkInfoService = networkInfoService;
        _windowManager = windowManager;

        CopyButton.Click += OnCopyButtonClick;
        RegenerateButton.Click += OnRegenerateButtonClick;

        // Configurar timer para atualizar countdown
        _updateTimer = new System.Timers.Timer(1000); // Atualizar a cada segundo
        _updateTimer.Elapsed += (s, e) =>
        {
            try
            {
                UpdateTimer();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro no timer do QR Code: {ex.Message}");
            }
        };
        _updateTimer.Start();

        // Registrar evento de atualização do QR Code
        _qrCodeService.QrCodeUpdated += OnQrCodeUpdated;

        // Carregar QR Code inicial
        _ = Task.Run(async () => await LoadQRCodeAsync());
    }

    private async Task LoadQRCodeAsync()
    {
        try
        {
            var qrCodeBytes = await _qrCodeService.GeneratePairingQrCodeAsync(512);
            var qrCodeData = await _qrCodeService.GetPairingQrCodeDataAsync();
            
            // Parse dos dados para obter informações
            var pairingData = JsonSerializer.Deserialize<QrCodePairingData>(qrCodeData, JsonOptions.Default);
            
            if (pairingData?.Pairing?.ExpiresAt != null)
            {
                _qrCodeExpiration = DateTime.Parse(pairingData.Pairing.ExpiresAt);
            }

            // Atualizar UI na thread principal
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                // Carregar imagem do QR Code
                using var stream = new MemoryStream(qrCodeBytes);
                QRCodeImage.Source = new Bitmap(stream);

                // Atualizar informações
                if (pairingData != null)
                {
                    ServerNameText.Text = pairingData.Server?.Name ?? Environment.MachineName;
                    ServerIpText.Text = pairingData.Server?.Ip ?? _networkInfoService.GetLocalIpAddress();
                    ServerPortText.Text = pairingData.Server?.Port.ToString() ?? "8766";
                    PinText.Text = pairingData.Pairing?.Pin ?? "000000";
                }

                UpdateTimer();
            });
        }
        catch (Exception ex)
        {
            // Log error e mostrar mensagem na UI
            System.Diagnostics.Debug.WriteLine($"Erro ao carregar QR Code: {ex.Message}");
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                try
                {
                    // Mostrar mensagem de erro na UI
                    var errorText = new Avalonia.Controls.TextBlock
                    {
                        Text = "Erro ao carregar QR Code. Tente regenerar.",
                        Foreground = Avalonia.Media.Brushes.Red,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
                    };
                    QRCodeImage.Source = null;
                }
                catch
                {
                    // Ignorar erros de UI
                }
            });
        }
    }

    private void OnQrCodeUpdated(object? sender, QrCodeUpdatedEventArgs e)
    {
        // Recarregar QR Code quando atualizado
        _ = Task.Run(async () => await LoadQRCodeAsync());
    }

    private void UpdateTimer()
    {
        // Atualizar na thread UI
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            try
            {
                var timeLeft = _qrCodeExpiration - DateTime.UtcNow;
                if (timeLeft.TotalSeconds < 0)
                {
                    TimerText.Text = "0:00";
                    TimerBadge.Background = Avalonia.Media.Brushes.Red;
                }
                else
                {
                    var minutes = (int)timeLeft.TotalMinutes;
                    var seconds = (int)timeLeft.TotalSeconds % 60;
                    TimerText.Text = $"{minutes}:{seconds:D2}";
                    
                    // Mudar cor quando próximo de expirar (menos de 1 minuto)
                    if (timeLeft.TotalSeconds < 60)
                    {
                        TimerBadge.Background = Avalonia.Media.Brushes.Orange;
                    }
                    else
                    {
                        TimerBadge.Background = Avalonia.Media.Brushes.Blue;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao atualizar timer: {ex.Message}");
            }
        });
    }

    private async void OnCopyButtonClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var ip = ServerIpText.Text;
            var port = ServerPortText.Text;
            var pin = PinText.Text;
            var text = $"{ip}:{port}:{pin}";
            
            await TopLevel.GetTopLevel(this)!.Clipboard!.SetTextAsync(text);
            
            CopyButton.Content = "Copiado!";
            await Task.Delay(2000);
            CopyButton.Content = "Copiar Informações";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao copiar: {ex.Message}");
        }
    }

    private async void OnRegenerateButtonClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            RegenerateButton.IsEnabled = false;
            RegenerateButton.Content = "Regenerando...";
            
            await _qrCodeService.RegenerateQrCodeAsync();
            await LoadQRCodeAsync();
            
            RegenerateButton.Content = "Regenerar QR Code";
            RegenerateButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao regenerar QR Code: {ex.Message}");
            RegenerateButton.Content = "Regenerar QR Code";
            RegenerateButton.IsEnabled = true;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _updateTimer?.Stop();
        _updateTimer?.Dispose();
        _qrCodeService.QrCodeUpdated -= OnQrCodeUpdated;
        base.OnClosed(e);
    }
}

