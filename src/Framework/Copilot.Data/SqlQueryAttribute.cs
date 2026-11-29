using Npgsql;

namespace Copilot.Data;

[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class SqlQueryAttribute(string path) : Attribute
{
    public string Path { get; } = path;
}
