using Avalonia.Controls;
using Avalonia.Media;

namespace MacroPadServer.Controls;

public partial class StatusIndicator : UserControl
{
    private string _status = "disconnected";
    private string _mode = "";

    public string Status
    {
        get => _status;
        set
        {
            _status = value;
            UpdateStatus();
        }
    }

    public string Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            UpdateStatus();
        }
    }

    public StatusIndicator()
    {
        InitializeComponent();
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var status = Status.ToLower();
        var mode = Mode;
        
        Color dotColor;
        string statusText;

        switch (status)
        {
            case "connected":
                dotColor = Colors.Green;
                statusText = "Conectado";
                break;
            case "connecting":
            case "discovering":
                dotColor = Colors.Orange;
                statusText = status == "connecting" ? "Conectando" : "Descobrindo";
                break;
            case "error":
                dotColor = Colors.Red;
                statusText = "Erro";
                break;
            default: // disconnected
                dotColor = Colors.Gray;
                statusText = "Desconectado";
                break;
        }

        if (!string.IsNullOrEmpty(mode))
        {
            statusText += $" ({mode})";
        }

        StatusDot.Fill = new SolidColorBrush(dotColor);
        StatusText.Text = statusText;
    }
}

