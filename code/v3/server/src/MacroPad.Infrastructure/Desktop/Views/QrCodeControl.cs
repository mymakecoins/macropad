using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace MacroPad.Infrastructure.Desktop.Views;

public sealed class QrCodeControl : Control
{
    public static readonly StyledProperty<bool[,]> MatrixProperty =
        AvaloniaProperty.Register<QrCodeControl, bool[,]>(nameof(Matrix));

    public bool[,] Matrix
    {
        get => GetValue(MatrixProperty);
        set => SetValue(MatrixProperty, value);
    }

    static QrCodeControl()
    {
        AffectsRender<QrCodeControl>(MatrixProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var matrix = Matrix;
        var bounds = Bounds;
        if (matrix is null || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        int rows = matrix.GetLength(0);
        int cols = matrix.GetLength(1);

        double size = Math.Min(bounds.Width, bounds.Height);
        double cellSize = size / cols;
        double offsetX = (bounds.Width - size) / 2.0;
        double offsetY = (bounds.Height - size) / 2.0;

        // Fundo Branco
        context.DrawRectangle(Brushes.White, null, new Rect(offsetX, offsetY, size, size));

        var blackBrush = Brushes.Black;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (matrix[r, c])
                {
                    var rect = new Rect(
                        offsetX + (c * cellSize),
                        offsetY + (r * cellSize),
                        cellSize + 0.5,
                        cellSize + 0.5);

                    context.DrawRectangle(blackBrush, null, rect);
                }
            }
        }
    }
}
