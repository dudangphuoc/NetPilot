namespace Copilot.Modules.Knowledge.Stores;

public static class StoreKinds
{
    public const string Builtin = "builtin";
    public const string PgVector = "pgvector";
    public const string Qdrant = "qdrant";

    public static readonly Guid BuiltinId = Guid.Parse("00000000-0000-0000-0000-0000000000b1");

    public const string DefaultCollection = "copilot_knowledge";
}
