using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Services.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AiLearningPlatform.Services.Implementations
{
    public class EmailService : IEmailService
    {
        private readonly EmailOptions _options;

        public EmailService(
            IOptions<EmailOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendCourseInvitationAsync(
            string email,
            string courseTitle,
            string inviterName,
            string invitationUrl)
        {
            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress(
                    _options.FromName,
                    _options.FromEmail));

            message.To.Add(
                MailboxAddress.Parse(email));

            message.Subject =
                $"Запрошення на курс «{courseTitle}»";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $"""
                    <h2>Вас запросили на курс</h2>

                    <p>
                        {inviterName} запрошує вас приєднатися
                        до курсу <strong>{courseTitle}</strong>.
                    </p>

                    <p>
                        <a href="{invitationUrl}">
                            Переглянути запрошення
                        </a>
                    </p>

                    <p>
                        Якщо ви не очікували цього запрошення,
                        просто проігноруйте цей лист.
                    </p>
                    """
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            await client.ConnectAsync(
                _options.Host,
                _options.Port,
                SecureSocketOptions.StartTls);

            await client.AuthenticateAsync(
                _options.Username,
                _options.Password);

            await client.SendAsync(message);

            await client.DisconnectAsync(true);
        }
    }
}