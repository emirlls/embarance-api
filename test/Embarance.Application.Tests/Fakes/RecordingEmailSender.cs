using System.Collections.Generic;
using System.Net.Mail;
using System.Threading.Tasks;
using Volo.Abp.Emailing;

namespace Embarance.Fakes;

/// <summary>Keeps the mails it is asked to send; can be told to fail like an unreachable SMTP server.</summary>
public class RecordingEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> Sent { get; } = [];
    public bool Fails { get; set; }

    public Task SendAsync(string to, string? subject, string? body, bool isBodyHtml = true, AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
    {
        if (Fails)
        {
            throw new SmtpException("unreachable");
        }

        Sent.Add((to, subject ?? "", body ?? ""));
        return Task.CompletedTask;
    }

    public Task SendAsync(string from, string to, string? subject, string? body, bool isBodyHtml = true, AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
        => SendAsync(to, subject, body, isBodyHtml, additionalEmailSendingArgs);

    public Task SendAsync(MailMessage mail, bool normalize = true)
        => SendAsync(mail.To.ToString(), mail.Subject, mail.Body, mail.IsBodyHtml);

    public Task QueueAsync(string to, string subject, string body, bool isBodyHtml = true, AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
        => SendAsync(to, subject, body, isBodyHtml, additionalEmailSendingArgs);

    public Task QueueAsync(string from, string to, string subject, string body, bool isBodyHtml = true, AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
        => SendAsync(to, subject, body, isBodyHtml, additionalEmailSendingArgs);
}
