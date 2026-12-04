using System.Security.Cryptography;

namespace Copilot.Modules.Tasks.Access;

public static class JoinCodes
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string New()
    {
        Span<byte> bytes = stackalloc byte[16];
        RandomNumberGenerator.Fill(bytes);
        Span<char> chars = stackalloc char[16];
        for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[bytes[i] & 31];
        return new string(chars);
    }

    public static string Normalize(string? code) => (code ?? "").Trim().ToUpperInvariant();
}
