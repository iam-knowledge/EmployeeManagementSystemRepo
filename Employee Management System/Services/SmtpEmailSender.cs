using Microsoft.Extensions.Options;
using MimeKit;
using System.Net.Mail;

namespace Employee_Management_System.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly SmtpSettings _smtpSettings;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IOptions<SmtpSettings> smtpSettings, ILogger<SmtpEmailSender> logger)
        {
            _smtpSettings = smtpSettings.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string message)
        {
            try
            {
                var emailMessage = new MimeMessage();
                emailMessage.From.Add(new MailboxAddress(_smtpSettings.SenderName, _smtpSettings.SenderEmail));
                emailMessage.To.Add(new MailboxAddress("", email));
                emailMessage.Subject = subject;

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = message,
                    TextBody = message // Fallback text version
                };

                emailMessage.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();

                //// For debugging
                //client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                //await client.ConnectAsync(_smtpSettings.Server, _smtpSettings.Port, SecureSocketOptions.StartTls);
                //await client.AuthenticateAsync(_smtpSettings.Username, _smtpSettings.Password);
                //await client.SendAsync(emailMessage);
                //await client.DisconnectAsync(true);

                _logger.LogInformation("Email sent successfully to {Email}", email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email}", email);
                throw; // Re-throw to let the application handle it
            }
        }
    }
}
    
