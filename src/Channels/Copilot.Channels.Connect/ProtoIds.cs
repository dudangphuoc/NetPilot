using Copilot.Cqrs;

namespace Copilot.Channels.Connect;

/// <summary>Proto carries ids as strings; parse failures are INVALID_ARGUMENT with the field name.</summary>
public static class ProtoIds
{
    public static Guid Parse(string value, string field) =>
        Guid.TryParse(value, out var id) ? id : throw new InvalidArgumentException("VALIDATION_FAILED", $"{field} must be a UUID", new Dictionary<string, string> { [field] = "Must be a UUID" });

    public static Guid? ParseOptional(string value, string field) => string.IsNullOrEmpty(value) ? null : Parse(value, field);
}
