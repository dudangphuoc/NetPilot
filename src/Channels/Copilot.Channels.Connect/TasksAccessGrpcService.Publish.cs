using Copilot.Cqrs;
using Copilot.Modules.Tasks.Public;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

public sealed partial class TasksAccessGrpcService
{
    public override async Task<V1.GetProjectPublishResponse> GetProjectPublish(V1.GetProjectPublishRequest r, ServerCallContext context)
    {
        var state = await mediator.Query(new GetProjectPublishQuery(Project(r.ProjectId)), context.CancellationToken);
        return new() { Enabled = state.Enabled, Slug = state.Slug, ShowComments = state.ShowComments, PublishedAt = Ts(state.PublishedAt) };
    }

    public override async Task<V1.SetProjectPublishResponse> SetProjectPublish(V1.SetProjectPublishRequest r, ServerCallContext context)
    {
        var state = await mediator.Send(new SetProjectPublishCommand(Project(r.ProjectId), r.Enabled, r.ShowComments), context.CancellationToken);
        return new() { Enabled = state.Enabled, Slug = state.Slug, ShowComments = state.ShowComments, PublishedAt = Ts(state.PublishedAt) };
    }
}
