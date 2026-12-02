using Copilot.Modules.Knowledge.Ingestion;
using Copilot.Modules.Knowledge.Persistence;

namespace Copilot.Modules.Knowledge.Commands;

public sealed record WorkspaceStoreView(StoreStatusRow Status, QuotaLimit Quota, QuotaLimit? WorkspaceQuota, QuotaLimit InstanceDefault);
