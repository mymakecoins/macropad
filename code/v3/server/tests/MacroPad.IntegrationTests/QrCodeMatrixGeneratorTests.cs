using MacroPad.Infrastructure.Desktop.QrCode;

namespace MacroPad.IntegrationTests;

public sealed class QrCodeMatrixGeneratorTests
{
    [Fact]
    public void GenerateMatrix_creates_valid_2d_boolean_grid()
    {
        var payload = "macropad://pairing?sessionId=00000000-0000-0000-0000-000000000001&pin=123456";
        var matrix = QrCodeMatrixGenerator.GenerateMatrix(payload);

        Assert.NotNull(matrix);
        Assert.True(matrix.GetLength(0) >= 21); // QR Code Version 1 minimum size is 21x21
        Assert.Equal(matrix.GetLength(0), matrix.GetLength(1));

        // Corners (Finder Patterns) must contain black modules
        Assert.True(matrix[0, 0]);
        Assert.True(matrix[0, 6]);
        Assert.True(matrix[6, 0]);
    }
}
