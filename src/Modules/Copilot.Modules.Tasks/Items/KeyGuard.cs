using System.Globalization;
using System.Text.RegularExpressions;
using Copilot.Cqrs;
using Npgsql;

namespace Copilot.Modules.Tasks.Items;

public static partial class KeyGuard
{
    private const string KeyConstraint = "items_workspace_id_key_key";

    public static ConflictException Taken(string key) => new("TASKS_ITEM_KEY_TAKEN", $"Another task already has the key {key}");

    public static TaskKeyParts? Split(string key)
    {
        var m = Numbered().Match(key);
        return m.Success && int.TryParse(m.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? new(m.Groups[1].Value, n) : null;
    }

    public static async Task RunAsync(Func<Task> write)
    {
        try { await write(); }
        catch (PostgresException e) when (e is { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: KeyConstraint })
        {
            throw new ConflictException("TASKS_ITEM_KEY_TAKEN", "Another task already has this key");
        }
    }

    public static async Task<T> RunAsync<T>(Func<Task<T>> write)
    {
        try { return await write(); }
        catch (PostgresException e) when (e is { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: KeyConstraint })
        {
            throw new ConflictException("TASKS_ITEM_KEY_TAKEN", "Another task already has this key");
        }
    }

    [GeneratedRegex("^([A-Z][A-Z0-9_]{0,19})-([0-9]{1,9})$")]
    private static partial Regex Numbered();
}
