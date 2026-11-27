using Copilot.Data;

namespace Copilot.Modules.Identity.Persistence;

/// <summary>Typed SQL for the email flows (C-46): one-time links and the mail outbox.</summary>
public static partial class EmailSql
{
    [SqlQuery("Iam/GetMailUser.sql")]
    public static partial Task<MailUserRow?> GetMailUserAsync(this IReadSession db, string email, CancellationToken ct);

    [SqlQuery("Iam/InsertEmailToken.sql")]
    public static partial Task InsertEmailTokenAsync(this IWriteSession db, string tokenHash, Guid userId, string purpose, DateTimeOffset now, DateTimeOffset expiresAt,
        CancellationToken ct);

    [SqlQuery("Iam/EmailTokenIssuedSince.sql")]
    public static partial Task<bool> EmailTokenIssuedSinceAsync(this IReadSession db, Guid userId, string purpose, DateTimeOffset since, CancellationToken ct);

    [SqlQuery("Iam/UseEmailToken.sql")]
    public static partial Task<Guid?> UseEmailTokenAsync(this IWriteSession db, string tokenHash, string purpose, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/MarkEmailVerified.sql")]
    public static partial Task MarkEmailVerifiedAsync(this IWriteSession db, Guid userId, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/EnqueueMail.sql")]
    public static partial Task EnqueueMailAsync(this IWriteSession db, Guid id, string kind, string toAddress, string subject, string textBody, string htmlBody,
        DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/ClaimMail.sql")]
    public static partial Task<ClaimedMailRow?> ClaimMailAsync(this IWriteSession db, DateTimeOffset now, DateTimeOffset leaseUntil, CancellationToken ct);

    [SqlQuery("Iam/MarkMailSent.sql")]
    public static partial Task MarkMailSentAsync(this IWriteSession db, Guid id, DateTimeOffset now, CancellationToken ct);

    [SqlQuery("Iam/RetryMail.sql")]
    public static partial Task RetryMailAsync(this IWriteSession db, Guid id, bool giveUp, DateTimeOffset retryAt, string error, CancellationToken ct);
}
