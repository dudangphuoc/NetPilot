using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Copilot.Modules.Tasks.GitHub.Api;

public static class GitHubJwt
{
    private static readonly string Header = Base64Url.EncodeToString("""{"alg":"RS256","typ":"JWT"}"""u8);

    public static string Create(string appId, string privateKeyPem, DateTimeOffset now)
    {
        var issued = now.ToUnixTimeSeconds() - 60;
        var payload = GitHubJson.Write(w =>
        {
            w.WriteNumber("iat", issued);
            w.WriteNumber("exp", issued + 540);
            w.WriteString("iss", appId);
        });
        var unsigned = Header + "." + Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload));
        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);
        var signature = rsa.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return unsigned + "." + Base64Url.EncodeToString(signature);
    }

    public static void Validate(string privateKeyPem)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);
    }
}
