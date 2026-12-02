using Copilot.Security;
using Npgsql;

namespace Copilot.Modules.Knowledge.Stores;

public sealed class PgVectorStoreFactory(IClock clock) : IVectorStoreFactory
{
    public string Kind => StoreKinds.PgVector;

    public IVectorStore Create(VectorStoreSettings settings)
    {
        var schema = PgVectorConnection.Schema(settings.Collection);
        var source = new NpgsqlSlimDataSourceBuilder(PgVectorConnection.ForStore(settings.Secret, schema)).EnableArrays().Build();
        return new PgVectorStore(source, schema, clock);
    }
}
