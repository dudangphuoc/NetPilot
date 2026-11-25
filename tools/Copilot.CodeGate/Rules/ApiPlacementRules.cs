using System.Text.RegularExpressions;

namespace Copilot.CodeGate.Rules;

/// <summary>CPAPI001: endpoints and gRPC service classes live only in Channels projects and the Server host's Http
/// folder.</summary>
public static partial class ApiPlacementRules
{
    private const string ChannelsRoot = "src/Channels/";
    private const string ServerHttp = "src/Hosts/Copilot.Server/Http/";

    public static IEnumerable<Finding> Check(RepoFiles repo)
    {
        foreach (var file in repo.Under("src", "*.cs"))
        {
            var path = repo.Relative(file);
            var text = File.ReadAllText(file);
            var inChannels = path.StartsWith(ChannelsRoot, StringComparison.Ordinal);
            var inHttp = path.StartsWith(ServerHttp, StringComparison.Ordinal);
            if (!inChannels && !inHttp && EndpointMapping().IsMatch(text))
                yield return new("CPAPI001", path, path, "maps endpoints outside src/Channels and Server/Http");
            if (!inChannels && GrpcServiceClass().IsMatch(text))
                yield return new("CPAPI001", path, path, "gRPC service class outside src/Channels");
        }
    }

    [GeneratedRegex(@"\.(MapGrpcService<|MapGet\(|MapPost\(|MapPut\(|MapDelete\(|MapPatch\(|MapMethods\(|Map\(""/)")]
    private static partial Regex EndpointMapping();

    [GeneratedRegex(@"class \w+\([^)]*\)\s*:\s*\w+\.\w+ServiceBase|class \w+\s*:\s*\w+\.\w+ServiceBase")]
    private static partial Regex GrpcServiceClass();
}
