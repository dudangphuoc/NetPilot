using System.Security.Cryptography;
using System.Text;

namespace Copilot.Modules.Knowledge.Ingestion;

public static class ContentHash
{
    public static string Of(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static string OfChunks(IEnumerable<string> texts) => Of(string.Join('\n', texts.Select(Of)));
}
