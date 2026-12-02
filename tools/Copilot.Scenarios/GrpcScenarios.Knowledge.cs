using System.Security.Cryptography;
using Copilot.Contracts.V1;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

namespace Copilot.Scenarios;

public static partial class GrpcScenarios
{
    private static readonly TimeSpan ReadyWait = TimeSpan.FromMinutes(20);

    private static async Task<string?> KnowledgePushFolder(GrpcChannel channel, IdentityService.IdentityServiceClient identity, Metadata auth, string folder)
    {
        var ws = (await identity.GetMeAsync(new GetMeRequest(), auth)).Workspaces[0].WorkspaceId;
        var knowledge = new KnowledgeService.KnowledgeServiceClient(channel);
        var documents = KnowledgeDocuments(folder);
        if (documents.Count == 0) return $"no .md files under {folder}";
        var saved = await knowledge.SaveConnectorAsync(new SaveConnectorRequest
        {
            WorkspaceId = ws, Name = "scenario-push-" + Guid.CreateVersion7().ToString("N")[..8], Kind = "push", Scope = "workspace", Timezone = "UTC", Enabled = true,
        }, auth);
        var id = saved.Connector.Id;
        try
        {
            var first = await PushAllAsync(knowledge, auth, ws, id, documents);
            var second = await PushAllAsync(knowledge, auth, ws, id, documents);
            if (first.Count(r => r == "added") != documents.Count) return $"first push: {string.Join(",", first.GroupBy(r => r).Select(g => g.Key + "=" + g.Count()))}";
            if (second.Any(r => r != "unchanged")) return $"second push: {string.Join(",", second.GroupBy(r => r).Select(g => g.Key + "=" + g.Count()))}";
            var waited = await WaitReadyAsync(knowledge, auth, ws, id, documents.Count);
            if (waited is not null) return waited;
            var query = documents[0].Query;
            var hits = await knowledge.SearchAsync(new SearchRequest { WorkspaceId = ws, Query = query, Limit = 5 }, auth);
            return hits.Hits.Count > 0 ? null : $"search '{query}' found nothing";
        }
        finally
        {
            await knowledge.DeleteConnectorAsync(new DeleteConnectorRequest { WorkspaceId = ws, Id = id, KeepSources = false }, auth);
        }
    }

    private static List<(string Id, string Name, byte[] Content, string Query)> KnowledgeDocuments(string folder) =>
    [
        .. Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(path => (Id: Path.GetRelativePath(folder, path).Replace('\\', '/'), Name: Path.GetFileName(path), Content: File.ReadAllBytes(path)))
            .Where(d => d.Content.Length is > 0 and <= 25 * 1024 * 1024 && System.Text.Encoding.UTF8.GetString(d.Content).Trim().Length > 0)
            .Select(d => (d.Id, d.Name, d.Content, Query: FirstLine(d.Content))),
    ];

    private static string FirstLine(byte[] content)
    {
        var line = System.Text.Encoding.UTF8.GetString(content).Split('\n').Select(l => l.Trim('#', ' ', '\r', '\t')).FirstOrDefault(l => l.Length > 0) ?? "";
        return line.Length > 120 ? line[..120] : line;
    }

    private static async Task<List<string>> PushAllAsync(KnowledgeService.KnowledgeServiceClient knowledge, Metadata auth, string ws, string connector,
        List<(string Id, string Name, byte[] Content, string Query)> documents)
    {
        List<string> results = [with(capacity: documents.Count)];
        foreach (var d in documents)
        {
            var reply = await knowledge.UpsertDocumentAsync(new UpsertDocumentRequest
            {
                WorkspaceId = ws, ConnectorId = connector, ExternalId = d.Id, Version = Convert.ToHexStringLower(SHA256.HashData(d.Content)), Name = d.Name,
                Content = ByteString.CopyFrom(d.Content),
            }, auth);
            results.Add(reply.Result);
        }
        return results;
    }

    private static async Task<string?> WaitReadyAsync(KnowledgeService.KnowledgeServiceClient knowledge, Metadata auth, string ws, string connector, int expected)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var states = "";
        while (clock.Elapsed < ReadyWait)
        {
            var mine = await ConnectorSourcesAsync(knowledge, auth, ws, connector);
            states = string.Join(",", mine.GroupBy(s => s.Status).Select(g => g.Key + "=" + g.Count()));
            if (mine.Count == expected && mine.All(s => s.Status is "ready" or "failed"))
                return mine.All(s => s.Status == "ready") ? null : "failed sources: " + string.Join("; ", mine.Where(s => s.Status == "failed").Take(3).Select(s => s.ExternalId + " " + s.Error));
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
        return $"sources not ready after {ReadyWait.TotalSeconds} s: {states}";
    }

    private static async Task<List<KnowledgeSource>> ConnectorSourcesAsync(KnowledgeService.KnowledgeServiceClient knowledge, Metadata auth, string ws, string connector)
    {
        List<KnowledgeSource> all = [];
        var request = new ListSourcesRequest { WorkspaceId = ws, Scope = "workspace", Limit = 200 };
        while (true)
        {
            var page = await knowledge.ListSourcesAsync(request, auth);
            all.AddRange(page.Sources.Where(s => s.ConnectorId == connector));
            if (!page.More || page.Sources.Count == 0) return all;
            request.BeforeAt = page.Sources[^1].CreatedAt;
            request.BeforeId = page.Sources[^1].Id;
        }
    }
}
