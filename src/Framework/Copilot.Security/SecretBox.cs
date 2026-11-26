using System.Security.Cryptography;

namespace Copilot.Security;

/// <summary>AES-256-GCM for secrets at rest (20/06 §2): nonce | tag | ciphertext, bound to an owner id as associated
/// data so a row's secret cannot be copied onto another row. Master keys carry a version for rotation.</summary>
public sealed class SecretBox
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly Dictionary<int, byte[]> _keys;

    public SecretBox(IReadOnlyDictionary<int, byte[]> keys)
    {
        if (keys.Count == 0 || keys.Values.Any(k => k.Length != 32)) throw new ArgumentException("SecretBox needs 32-byte keys", nameof(keys));
        _keys = keys.ToDictionary();
        CurrentVersion = _keys.Keys.Max();
    }

    public int CurrentVersion { get; }

    /// <summary>"1:base64;2:base64" — the highest version encrypts, every listed version decrypts.</summary>
    public static SecretBox Parse(string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec)) throw new InvalidOperationException("Security:SecretKeys must be set (version:base64 of 32 bytes)");
        var keys = spec.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => part.Split(':', 2))
            .ToDictionary(p => int.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), p => Convert.FromBase64String(p[1]));
        return new SecretBox(keys);
    }

    public byte[] Seal(string plaintext, Guid owner)
    {
        var data = System.Text.Encoding.UTF8.GetBytes(plaintext);
        var output = new byte[NonceSize + TagSize + data.Length];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_keys[CurrentVersion], TagSize);
        aes.Encrypt(nonce, data, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize), owner.ToByteArray());
        CryptographicOperations.ZeroMemory(data);
        return output;
    }

    public string Open(byte[] sealedValue, int version, Guid owner)
    {
        if (!_keys.TryGetValue(version, out var key)) throw new CryptographicException($"Unknown secret key version {version}");
        var plain = new byte[sealedValue.Length - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        try
        {
            aes.Decrypt(sealedValue.AsSpan(0, NonceSize), sealedValue.AsSpan(NonceSize + TagSize), sealedValue.AsSpan(NonceSize, TagSize), plain, owner.ToByteArray());
            return System.Text.Encoding.UTF8.GetString(plain);
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }
}
