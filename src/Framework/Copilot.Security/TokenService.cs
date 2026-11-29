using System.Security.Cryptography;
using System.Text;

namespace Copilot.Security;

public sealed class TokenService(byte[] pepper)
{
    public static string New(string prefix) => prefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(20));

    public string Hash(string token) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(pepper, Encoding.UTF8.GetBytes(token)));
}
