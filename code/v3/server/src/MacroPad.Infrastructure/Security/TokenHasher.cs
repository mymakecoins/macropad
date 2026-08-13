using System.Security.Cryptography;
using System.Text;

namespace MacroPad.Infrastructure.Security;

public sealed class TokenHasher
{
    public string Hash(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
    }

    public bool Verify(string rawToken, string expectedHash) =>
        CryptographicOperations.FixedTimeEquals(Convert.FromHexString(Hash(rawToken)), Convert.FromHexString(expectedHash));
}
