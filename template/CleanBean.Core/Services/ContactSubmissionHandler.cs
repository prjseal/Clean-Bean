using CleanBean.Core.Persistence;
using Umbraco.Cms.Core.Mail;
using Umbraco.Cms.Core.Models.Email;

namespace CleanBean.Core.Services;

/// <summary>
/// What happens to a contact message once it has passed validation: it is
/// stored in cleanBeanContactSubmission, then emailed to the café. Storing
/// comes first, so a message is never lost if the email can't be sent. Used by
/// the Contact page's form and by the headless API.
/// </summary>
public class ContactSubmissionHandler
{
    private readonly ContactService _contactService;
    private readonly IEmailSender _emailSender;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ContactSubmissionHandler> _logger;

    public ContactSubmissionHandler(
        ContactService contactService,
        IEmailSender emailSender,
        IConfiguration configuration,
        ILogger<ContactSubmissionHandler> logger)
    {
        _contactService = contactService;
        _emailSender = emailSender;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ContactSubmissionDto> SubmitAsync(string name, string email, string message)
    {
        ContactSubmissionDto submission = _contactService.Add(name.Trim(), email.Trim(), message.Trim());

        // The café's inbox. Its own setting, not Site Settings' public email
        // address, which is a made-up example address in the starter content.
        var to = _configuration["Cafe:ContactForm:To"];
        if (_emailSender.CanSendRequiredEmail() && !string.IsNullOrWhiteSpace(to))
        {
            try
            {
                var mail = new EmailMessage(
                    from: null,
                    to: [to],
                    cc: null,
                    bcc: null,
                    replyTo: [submission.Email],
                    subject: $"Contact form: message from {submission.Name}",
                    body: $"{submission.Name} <{submission.Email}> sent a message through the Contact page:\n\n{submission.Message}\n\nReply to this email to answer them.\n\n(Message #{submission.Id}, {submission.CreatedUtc:u})",
                    isBodyHtml: false,
                    attachments: null);
                await _emailSender.SendAsync(mail, "ContactForm");
            }
            catch (Exception ex)
            {
                // Stored already, so the visitor still gets a success message.
                _logger.LogError(ex, "Contact form: message #{Id} was stored but the email to the café failed.", submission.Id);
            }
        }
        else
        {
            _logger.LogWarning(
                "Contact form: message #{Id} stored, but no email was sent (SMTP or Cafe:ContactForm:To is not configured).",
                submission.Id);
        }

        return submission;
    }
}
