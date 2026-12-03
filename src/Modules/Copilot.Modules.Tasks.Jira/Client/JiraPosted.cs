using System.Net;

namespace Copilot.Modules.Tasks.Jira.Client;

public sealed record JiraPosted(string? Id, int Status, string Error)
{
    public static JiraPosted Created(string id) => new(id, 201, "");

    public static JiraPosted Rejected(int status, string error) => new(null, status, error);

    public static bool IsPermanent(HttpStatusCode status) =>
        status is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.RequestEntityTooLarge;
}
