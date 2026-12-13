using System.Security.Cryptography;
using System.Text;

namespace PRLab.Application.Utilities;

public static class ContentFingerprintCalculator
{
    public static string Calculate(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var bytes = Encoding.UTF8.GetBytes(content);
        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}