
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;

namespace AiLearningPlatform.Services.Implementations
{
    public class EmailService : IEmailService
    {
        private readonly HttpClient _httpClient;
        private readonly EmailOptions _options;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            HttpClient httpClient,
            IOptions<EmailOptions> options,
            ILogger<EmailService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task SendCourseInvitationAsync(
            string email,
            string courseTitle,
            string inviterName,
            string invitationUrl)
        {
            var safeCourseTitle = WebUtility.HtmlEncode(courseTitle);
            var safeInviterName = WebUtility.HtmlEncode(inviterName);
            var safeUrl = WebUtility.HtmlEncode(invitationUrl);


            var html = $"""
    <!DOCTYPE html>
    <html lang="uk">
    <head>
        <meta charset="UTF-8">
        <meta name="viewport"
              content="width=device-width, initial-scale=1.0">
        <title>Запрошення на курс iLearn</title>
    </head>

    <body style="
        margin:0;
        padding:0;
        background-color:#f3f4f8;
        font-family:Arial,Helvetica,sans-serif;
        color:#111827;">

        <table role="presentation"
               cellpadding="0"
               cellspacing="0"
               border="0"
               width="100%"
               style="background-color:#f3f4f8;">

            <tr>
                <td align="center"
                    style="padding:40px 16px;">

                    <table role="presentation"
                           cellpadding="0"
                           cellspacing="0"
                           border="0"
                           width="100%"
                           style="
                               max-width:560px;
                               background-color:#ffffff;
                               border-radius:12px;
                               overflow:hidden;">

                        <!-- HEADER -->
                        <tr>
                            <td align="center"
                                bgcolor="#4f46e5"
                                style="
                                    padding:28px 24px;
                                    background-color:#4f46e5;">

                                <h1 style="
                                    margin:0;
                                    font-size:30px;
                                    font-weight:700;
                                    color:#ffffff;">
                                    iLearn<span style="color:#c7d2fe;">.</span>
                                </h1>

                                <p style="
                                    margin:8px 0 0;
                                    font-size:13px;
                                    color:#e0e7ff;">
                                    Навчайся розумніше
                                </p>

                            </td>
                        </tr>

                        <!-- CONTENT -->
                        <tr>
                            <td style="padding:36px 32px;">

                                <h2 style="
                                    margin:0 0 20px;
                                    font-size:23px;
                                    line-height:1.3;
                                    color:#111827;">
                                    Вас запросили на курс! 🎓
                                </h2>

                                <p style="
                                    margin:0 0 16px;
                                    font-size:15px;
                                    line-height:1.7;
                                    color:#4b5563;">
                                    Вітаємо!
                                </p>

                                <p style="
                                    margin:0 0 24px;
                                    font-size:15px;
                                    line-height:1.7;
                                    color:#4b5563;">
                                    <strong>{safeInviterName}</strong>
                                    запрошує вас приєднатися
                                    до навчального курсу
                                    на платформі <strong>iLearn</strong>.
                                </p>

                                <!-- COURSE CARD -->
                                <table role="presentation"
                                       width="100%"
                                       cellpadding="0"
                                       cellspacing="0"
                                       border="0"
                                       style="
                                           background-color:#f5f4ff;
                                           border-radius:8px;">

                                    <tr>
                                        <td style="padding:20px 24px;">

                                            <p style="
                                                margin:0 0 8px;
                                                font-size:11px;
                                                font-weight:700;
                                                letter-spacing:1px;
                                                color:#6b7280;">
                                                НАЗВА КУРСУ
                                            </p>

                                            <p style="
                                                margin:0;
                                                font-size:18px;
                                                font-weight:600;
                                                line-height:1.5;
                                                color:#312e81;">
                                                {safeCourseTitle}
                                            </p>

                                        </td>
                                    </tr>
                                </table>

                                <!-- BUTTON -->
                                <table role="presentation"
                                       cellpadding="0"
                                       cellspacing="0"
                                       border="0"
                                       align="center"
                                       style="margin:30px auto;">

                                    <tr>
                                        <td align="center"
                                            bgcolor="#4f46e5"
                                            style="
                                                border-radius:8px;
                                                background-color:#4f46e5;">

                                            <a href="{safeUrl}"
                                               target="_blank"
                                               style="
                                                   display:inline-block;
                                                   padding:15px 28px;
                                                   color:#ffffff;
                                                   font-size:15px;
                                                   font-weight:600;
                                                   text-decoration:none;">
                                                Переглянути запрошення →
                                            </a>

                                        </td>
                                    </tr>
                                </table>

                                <p style="
                                    margin:0 0 24px;
                                    font-size:13px;
                                    line-height:1.7;
                                    text-align:center;
                                    color:#6b7280;">
                                    Перейдіть за посиланням,
                                    щоб переглянути курс
                                    та прийняти запрошення.
                                </p>

                                <hr style="
                                    border:0;
                                    border-top:1px solid #e5e7eb;
                                    margin:24px 0;">

                                <p style="
                                    margin:0;
                                    font-size:12px;
                                    line-height:1.7;
                                    color:#9ca3af;">
                                    Якщо ви не очікували цього
                                    запрошення, просто
                                    проігноруйте цей лист.
                                </p>

                            </td>
                        </tr>

                        <!-- FOOTER -->
                        <tr>
                            <td align="center"
                                bgcolor="#f9fafb"
                                style="
                                    padding:22px 24px;
                                    background-color:#f9fafb;
                                    border-top:1px solid #f3f4f6;">

                                <p style="
                                    margin:0 0 8px;
                                    font-size:12px;
                                    color:#6b7280;">
                                    © iLearn · Інтелектуальна
                                    навчальна платформа
                                </p>

                                <a href="https://ilearn.pp.ua"
                                   style="
                                       font-size:12px;
                                       color:#4f46e5;
                                       text-decoration:none;">
                                    ilearn.pp.ua
                                </a>

                            </td>
                        </tr>

                    </table>

                </td>
            </tr>

        </table>

    </body>
    </html>
    """;

            var requestBody = new
            {
                sender = new
                {
                    name = _options.FromName,
                    email = _options.FromEmail
                },
                to = new[]
                {
                    new { email }
                },
                subject = $"Запрошення на курс «{courseTitle}»",
                htmlContent = html
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.brevo.com/v3/smtp/email");

            request.Headers.Add("api-key", _options.ApiKey);

            request.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                _logger.LogError(
                    "Brevo email sending failed. StatusCode: {StatusCode}, Response: {Response}",
                    response.StatusCode,
                    error);

                throw new InvalidOperationException(
                    "Не вдалося надіслати email-запрошення.");
            }

            _logger.LogInformation(
                "Course invitation email accepted by Brevo for {Email}",
                email);
        }
    }
}
