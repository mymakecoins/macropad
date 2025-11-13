using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MacroPadServer.Services;

namespace MacroPadServer.Views;

public partial class SettingsWindow : Window
{
    private readonly WindowManagerService _windowManager;

    public SettingsWindow(WindowManagerService windowManager)
    {
        InitializeComponent();
        _windowManager = windowManager;

        CancelButton.Click += OnCancelButtonClick;
        SaveButton.Click += OnSaveButtonClick;

        // Carregar configurações atuais
        LoadSettings();
    }

    private void LoadSettings()
    {
        // TODO: Carregar configurações de appsettings.json ou outro storage
        ServerNameTextBox.Text = Environment.MachineName;
        WebSocketPortTextBox.Text = "8766";
        UdpPortTextBox.Text = "8765";
        PinExpirationTextBox.Text = "5";
        BaudRateTextBox.Text = "115200";
    }

    private void OnCancelButtonClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private async void OnSaveButtonClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            // Validar campos antes de salvar
            if (!int.TryParse(WebSocketPortTextBox.Text, out var wsPort) || wsPort < 1 || wsPort > 65535)
            {
                // Mostrar erro de validação
                WebSocketPortTextBox.Background = Avalonia.Media.Brushes.LightPink;
                return;
            }

            if (!int.TryParse(UdpPortTextBox.Text, out var udpPort) || udpPort < 1 || udpPort > 65535)
            {
                UdpPortTextBox.Background = Avalonia.Media.Brushes.LightPink;
                return;
            }

            // TODO: Salvar configurações em appsettings.json ou outro storage
            // Por enquanto, apenas fechar a janela
            
            SaveButton.Content = "Salvando...";
            SaveButton.IsEnabled = false;
            
            // Simular salvamento
            await System.Threading.Tasks.Task.Delay(500);
            
            Close();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao salvar configurações: {ex.Message}");
            SaveButton.Content = "Salvar Configurações";
            SaveButton.IsEnabled = true;
        }
    }
}

