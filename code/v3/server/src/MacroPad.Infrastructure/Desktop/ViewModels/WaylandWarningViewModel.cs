using MacroPad.Infrastructure.Platform;

namespace MacroPad.Infrastructure.Desktop.ViewModels;

public sealed class WaylandWarningViewModel
{
    public WaylandWarningViewModel(ILinuxSessionDetector sessionDetector)
    {
        SessionType = sessionDetector.DetectSessionType();
        IsWayland = SessionType == LinuxSessionType.Wayland;

        if (IsWayland)
        {
            Title = "Sessão Wayland Detectada - Aviso de Compatibilidade";
            BadgeText = "Aviso Wayland";
            RecommendationText = "O ambiente gráfico Wayland restringe a injeção global de teclas e mouse por motivos de segurança. O MacroPad está utilizando o modo virtual / uinput ou portal para garantir o funcionamento das macros.";
        }
        else
        {
            Title = "Sessão X11 Detectada";
            BadgeText = "Sessão X11";
            RecommendationText = "O servidor está operando no servidor gráfico X11 nativo. Suporte total a todas as ações de teclado e mouse com baixa latência.";
        }
    }

    public LinuxSessionType SessionType { get; }
    public bool IsWayland { get; }
    public string Title { get; }
    public string BadgeText { get; }
    public string RecommendationText { get; }
}
