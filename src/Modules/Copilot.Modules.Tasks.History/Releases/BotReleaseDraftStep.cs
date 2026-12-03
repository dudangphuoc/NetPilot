using Copilot.Cqrs;
using Copilot.Modules.Tasks.Bot;

namespace Copilot.Modules.Tasks.History.Releases;

public sealed class BotReleaseDraftStep : IBotJobStep
{
    public string Kind => BotKinds.ReleaseDraft;

    public async Task<string> RunAsync(IMediator mediator, BotStepInput input, CancellationToken ct)
    {
        var release = await mediator.Send(new DraftTaskReleaseCommand(input.WorkspaceId, input.ProjectId, input.Text("version"), "",
            input.Text("instructions") ?? "", null, null, ReleaseDocumentKind.Changes), ct);
        return $"Release draft {release.Version} (revision {release.Revision}, id {release.Id}): {release.Title}";
    }
}
