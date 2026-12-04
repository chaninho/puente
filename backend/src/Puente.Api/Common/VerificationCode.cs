using System.Security.Cryptography;
using System.Text;

namespace Puente.Api.Common;

public static class VerificationCode
{
    public static string Generate()
        => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public static string Hash(string code)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
        return Convert.ToHexString(bytes);
    }

    public static bool Matches(string hash, string code)
    {
        var left = Encoding.UTF8.GetBytes(hash);
        var right = Encoding.UTF8.GetBytes(Hash(code));
        return left.Length == right.Length
               && CryptographicOperations.FixedTimeEquals(left, right);
    }
}
