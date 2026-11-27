using Copilot.Data;
using Copilot.Modules.Identity.Persistence;
using Copilot.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Copilot.Modules.Identity.Mail;

/// <summary>Drains iam.mail_outbox over SMTP (SKIP LOCKED, so nodes share it); a failure retries with backoff
/// 2, 4, 8… minutes and gives up after six attempts. Sent and abandoned mails keep no body.</summary>
public sealed class MailWorker(IServiceScopeFactory scopes, IMailSender sender, MailOptions options, IClock clock, ILogger<MailWorker> log) : BackgroundService
{
    private const int MaxAttempts = 6;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            log.LogInformation("mail is off (Mail:Smtp:Host empty)");
            return;
        }
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                while (await ClaimAsync(stoppingToken) is { } mail) await SendAsync(mail, stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "mail worker poll failed"); }
        }
    }

    private async Task<ClaimedMailRow?> ClaimAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var now = clock.UtcNow;
        return await scope.ServiceProvider.GetRequiredService<IWriteSession>().ClaimMailAsync(now, now.AddMinutes(10), ct);
    }

    private async Task SendAsync(ClaimedMailRow mail, CancellationToken ct)
    {
        string? error = null;
        try { await sender.SendAsync(new OutgoingMail(mail.ToAddress, mail.Subject, mail.TextBody, mail.HtmlBody), ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            error = e.Message.Length > 500 ? e.Message[..500] : e.Message;
            log.LogWarning(e, "mail {Mail} attempt {Attempt} failed", mail.Id, mail.Attempts);
        }
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IWriteSession>();
        var now = clock.UtcNow;
        if (error is null) await db.MarkMailSentAsync(mail.Id, now, CancellationToken.None);
        else await db.RetryMailAsync(mail.Id, mail.Attempts >= MaxAttempts, now.AddMinutes(Math.Pow(2, mail.Attempts)), error, CancellationToken.None);
    }
}
