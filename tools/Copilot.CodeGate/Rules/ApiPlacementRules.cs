using System.Text.RegularExpressions;

namespace Copilot.CodeGate.Rules;

/// <summary>CPAPI001: endpoints and gRPC service classes live only in Channels projects, the Server host's Http folder
/// and the sidecar hosts: MAF runner (C-30, copilot.plugin.v1) and connector (C-36, copilot.connector.v1).</summary>
public static partial class ApiPlacementRules
{
    private const string ChannelsRoot = "src/Channels/";
    private const string ServerHttp = "src/Hosts/Copilot.Server/Http/";
    private static readonly string[] Sidecars = ["src/Hosts/Copilot.MafRunner/", "src/Hosts/Copilot.Connector/"];

    public static IEnumerable<Finding> Check(RepoFiles repo)
    {
        foreach (var file in repo.Under("src", "*.cs"))
        {
            var path = repo.Relative(file);
            var text = File.ReadAllText(file);
            var inChannels = path.StartsWith(ChannelsRoot, StringComparison.Ordinal);
            var inSidecar = Sidecars.Any(s => path.StartsWith(s, StringComparison.Ordinal));
            var inHttp = path.StartsWith(ServerHttp, StringComparison.Ordinal) || inSidecar;
            if (!inChannels && !inHttp && EndpointMapping().IsMatch(text))
                yield return new("CPAPI001", path, path, "maps endpoints outside src/Channels and Server/Http");
            if (!inChannels && !inSidecar && GrpcServiceClass().IsMatch(text))
                yield return new("CPAPI001", path, path, "gRPC service class outside src/Channels");
        }
    }

    [GeneratedRegex(@"\.(MapGrpcService<|MapGet\(|MapPost\(|MapPut\(|MapDelete\(|MapPatch\(|MapMethods\(|Map\(""/)")]
    private static partial Regex EndpointMapping();

    [GeneratedRegex(@"class \w+\([^)]*\)\s*:\s*\w+\.\w+ServiceBase|class \w+\s*:\s*\w+\.\w+ServiceBase")]
    private static partial Regex GrpcServiceClass();
}
