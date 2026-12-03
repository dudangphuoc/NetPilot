using Copilot.Cqrs;
using Copilot.Modules.Tasks.Sync;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed partial class TasksAccessGrpcService
{
    public override async Task<V1.RequestProjectSyncResponse> RequestProjectSync(V1.RequestProjectSyncRequest r, ServerCallContext context) =>
        new() { AlreadyRunning = await mediator.Send(new RequestProjectSyncCommand(Project(r.ProjectId), r.Source), context.CancellationToken) };

    public override async Task<V1.GetProjectSyncStateResponse> GetProjectSyncState(V1.GetProjectSyncStateRequest r, ServerCallContext context)
    {
        var response = new V1.GetProjectSyncStateResponse();
        response.Sources.AddRange((await mediator.Query(new GetProjectSyncStateQuery(Project(r.ProjectId)), context.CancellationToken)).Select(s =>
            new V1.ProjectSyncSourceState
            {
                Source = s.Source, State = s.State, StartedAt = Ts(s.StartedAt), FinishedAt = Ts(s.FinishedAt), Error = s.Error, Count = s.Count,
            }));
        return response;
    }
}
