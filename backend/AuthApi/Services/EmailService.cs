using AuthApi.Exceptions;
using AuthApi.Interfaces;
using AuthApi.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using RazorLight;

namespace AuthApi.Services
{
    public class EmailService(
        IOptions<SmtpSettings> smtpSettings,
        IOptions<EmailSettings> emailSettings,
        ILogger<EmailService> logger) : IEmailService
    {
        private static readonly string TemplatesPath = Path.Combine(AppContext.BaseDirectory, "Templates");

        private readonly SmtpSettings _smtpSettings = smtpSettings.Value;
        private readonly EmailSettings _emailSettings = emailSettings.Value;
        private readonly RazorLightEngine _razor = new RazorLightEngineBuilder()
            .UseFileSystemProject(TemplatesPath)
            .UseMemoryCachingProvider()
            .Build();

        public async Task SendEmailAsync(EmailModel emailData)
        {
            if (string.IsNullOrWhiteSpace(_smtpSettings.Host) || string.IsNullOrWhiteSpace(_emailSettings.Email))
                throw new SendEmailException("SMTP não configurado (EmailSettings / SMTPSetting).");

            var emailMessage = new MimeMessage();
            emailMessage.From.Add(new MailboxAddress(_emailSettings.Name, _emailSettings.Email));

            foreach (var toAddress in emailData.ToAddress)
                emailMessage.To.Add(MailboxAddress.Parse(toAddress));

            if (emailData.Ccs is not null)
                foreach (var cc in emailData.Ccs)
                    emailMessage.Cc.Add(MailboxAddress.Parse(cc));

            if (emailData.Ccos is not null)
                foreach (var cco in emailData.Ccos)
                    emailMessage.Bcc.Add(MailboxAddress.Parse(cco));

            emailMessage.Subject = emailData.Subject;

            var bodyBuilder = new BodyBuilder();

            if (!string.IsNullOrWhiteSpace(emailData.Template))
            {
                EnsureTemplateExists(emailData.Template);
                bodyBuilder.HtmlBody = await _razor.CompileRenderAsync($"{emailData.Template}.cshtml", emailData.TemplateModel);
            }

            if (emailData.Attachment is not null)
            {
                foreach (var anexo in emailData.Attachment.Where(a => a.Length > 0))
                {
                    using var memoryStream = new MemoryStream();
                    await anexo.CopyToAsync(memoryStream);
                    bodyBuilder.Attachments.Add(anexo.FileName, memoryStream.ToArray(), ContentType.Parse(anexo.ContentType));
                }
            }

            emailMessage.Body = bodyBuilder.ToMessageBody();

            try
            {
                using var client = new SmtpClient();
                await client.ConnectAsync(_smtpSettings.Host, int.Parse(_smtpSettings.Port), SecureSocketOptions.StartTls);

                if (!string.IsNullOrEmpty(_emailSettings.Username))
                    await client.AuthenticateAsync(_emailSettings.Username, _emailSettings.Password);

                await client.SendAsync(new SendRequest(emailMessage));
                await client.DisconnectAsync(true);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Erro ao enviar e-mail para {Destinatarios}. Assunto: {Assunto}.",
                    string.Join(", ", emailData.ToAddress), emailData.Subject);
                throw new SendEmailException("Erro ao enviar e-mail.");
            }
        }

        private static void EnsureTemplateExists(string templateName)
        {
            var path = Path.Combine(TemplatesPath, $"{templateName}.cshtml");
            if (!File.Exists(path))
                throw new NotFoundException($"Template '{templateName}.cshtml' não encontrado.");
        }
    }
}
