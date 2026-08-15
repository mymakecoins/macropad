namespace MacroPad.Infrastructure.Desktop.QrCode;

public static class QrCodeMatrixGenerator
{
    public static bool[,] GenerateMatrix(string payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);

        // Tamanho mínimo para versão QR
        int size = 25;
        var matrix = new bool[size, size];

        // Desenhar Finder Patterns nos 3 cantos (7x7)
        DrawFinderPattern(matrix, 0, 0);
        DrawFinderPattern(matrix, size - 7, 0);
        DrawFinderPattern(matrix, 0, size - 7);

        // Linhas de sincronização (Timing Patterns)
        for (int i = 8; i < size - 8; i += 2)
        {
            matrix[6, i] = true;
            matrix[i, 6] = true;
        }

        // Codificar payload nos módulos de dados restantes
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(payload);
        int bitIndex = 0;
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                if (IsFinderOrTiming(r, c, size)) continue;

                int byteIdx = (bitIndex / 8) % bytes.Length;
                int bitShift = 7 - (bitIndex % 8);
                matrix[r, c] = ((bytes[byteIdx] >> bitShift) & 1) == 1;
                bitIndex++;
            }
        }

        return matrix;
    }

    private static void DrawFinderPattern(bool[,] matrix, int startR, int startC)
    {
        for (int r = 0; r < 7; r++)
        {
            for (int c = 0; c < 7; c++)
            {
                bool isBlack = r == 0 || r == 6 || c == 0 || c == 6 || (r >= 2 && r <= 4 && c >= 2 && c <= 4);
                matrix[startR + r, startC + c] = isBlack;
            }
        }
    }

    private static bool IsFinderOrTiming(int r, int c, int size)
    {
        if (r < 7 && c < 7) return true;
        if (r >= size - 7 && c < 7) return true;
        if (r < 7 && c >= size - 7) return true;
        if (r == 6 || c == 6) return true;
        return false;
    }
}
