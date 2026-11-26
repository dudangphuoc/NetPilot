using Copilot.Cqrs;
using Copilot.Modules.Files.Commands;
using Grpc.Core;
using V1 = Copilot.Contracts.V1;

namespace Copilot.Channels.Connect;

/// <summary>FilesService (C-28): upload attachments; downloads go through GET /files/{id}.</summary>
public sealed class FilesGrpcService(IMediator mediator) : V1.FilesService.FilesServiceBase
{
    public override async Task<V1.UploadResponse> Upload(V1.UploadRequest request, ServerCallContext context)
    {
        var f = await mediator.Send(new UploadFileCommand(ProtoIds.ParseOptional(request.WorkspaceId, "workspace_id"), request.Name, request.MediaType,
            request.Content.ToByteArray()), context.CancellationToken);
        return new V1.UploadResponse { File = new V1.FileInfo { Id = f.Id.ToString(), Name = f.Name, MediaType = f.MediaType, SizeBytes = f.SizeBytes, Url = f.Url } };
    }
}
