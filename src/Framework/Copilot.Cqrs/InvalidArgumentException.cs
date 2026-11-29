namespace Copilot.Cqrs;

public sealed class InvalidArgumentException(string reason, string message, IReadOnlyDictionary<string, string>? fields = null)
    : AppException(reason, message, fields);
