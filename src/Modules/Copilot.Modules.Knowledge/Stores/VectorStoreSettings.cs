using System.Text;

namespace Copilot.Modules.Knowledge.Stores;

public sealed record VectorStoreSettings(Guid StoreId, string Kind, string Endpoint, string Collection, string Secret, int Dimensions,
    StoreHostGuard? Guard = null)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("StoreId = ").Append(StoreId).Append(", Kind = ").Append(Kind).Append(", Collection = ").Append(Collection).Append(", Dimensions = ").Append(Dimensions);
        return true;
    }
}
