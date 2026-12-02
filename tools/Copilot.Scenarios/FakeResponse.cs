namespace Copilot.Scenarios;

public sealed record FakeResponse(int Status, byte[] Body, string ContentType = "application/octet-stream", IReadOnlyDictionary<string, string>? Headers = null);
