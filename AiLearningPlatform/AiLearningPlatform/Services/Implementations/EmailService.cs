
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
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Запрошення на курс iLearn</title>
</head>

<body style="margin:0;padding:0;background-color:#f3f5f7;font-family:Arial,Helvetica,sans-serif;color:#263445;">

    <table role="presentation" cellpadding="0" cellspacing="0" border="0"
           width="100%" bgcolor="#f3f5f7">
        <tr>
            <td align="center" style="padding:36px 16px;">

                <table role="presentation" cellpadding="0" cellspacing="0"
                       border="0" width="100%"
                       style="max-width:700px;background-color:#ffffff;border:1px solid #e4e9ee;border-radius:10px;overflow:hidden;">

                    <tr>
                        <td style="padding:28px 42px 24px;border-bottom:1px solid #e4e9ee;">

                            <h1 style="margin:0;font-size:27px;font-weight:700;letter-spacing:-0.7px;color:#263445;">
                                iLearn
                            </h1>

                            <p style="margin:6px 0 0;font-size:12px;color:#84909b;">
                                Навчальна платформа
                            </p>

                        </td>
                    </tr>

                    <tr>
                        <td style="padding:38px 42px 36px;">

                            <p style="margin:0 0 15px;font-size:11px;font-weight:700;letter-spacing:1px;color:#718397;">
                                ЗАПРОШЕННЯ НА КУРС
                            </p>

                            <h2 style="margin:0 0 26px;font-size:25px;font-weight:700;line-height:1.35;color:#263445;">
                                Вас запросили приєднатися до курсу
                            </h2>

                            <p style="margin:0 0 16px;font-size:15px;line-height:1.7;color:#526171;">
                                Вітаємо!
                            </p>

                            <p style="margin:0 0 28px;font-size:15px;line-height:1.7;color:#526171;">
                                Викладач <strong style="color:#263445;">{safeInviterName}</strong>
                                запрошує вас приєднатися до навчального курсу
                                на платформі <strong style="color:#263445;">iLearn</strong>.
                            </p>

                            <table role="presentation" cellpadding="0"
                                   cellspacing="0" border="0" width="100%"
                                   style="background-color:#f6f8fa;border:1px solid #e4e9ee;border-radius:6px;">
                                <tr>
                                    <td style="padding:22px 25px;">

                                        <p style="margin:0 0 9px;font-size:11px;font-weight:700;letter-spacing:0.7px;color:#718397;">
                                            НАЗВА КУРСУ
                                        </p>

                                        <p style="margin:0;font-size:18px;font-weight:600;line-height:1.5;color:#263445;">
                                            {safeCourseTitle}
                                        </p>

                                    </td>
                                </tr>
                            </table>

                            <table role="presentation" cellpadding="0"
                                   cellspacing="0" border="0"
                                   style="margin:30px 0 20px;">
                                <tr>
                                    <td bgcolor="#344b63"
                                        style="background-color:#344b63;border-radius:6px;">

                                        <a href="{safeUrl}"
                                           target="_blank"
                                           style="display:inline-block;padding:15px 27px;font-size:14px;font-weight:600;line-height:1.4;color:#ffffff;text-decoration:none;">
                                            Переглянути запрошення
                                        </a>

                                    </td>
                                </tr>
                            </table>

                            <p style="margin:0 0 28px;font-size:13px;line-height:1.7;color:#718397;">
                                Перейдіть за посиланням, щоб переглянути курс
                                та прийняти запрошення.
                            </p>

                            <table role="presentation" width="100%"
                                   cellpadding="0" cellspacing="0" border="0">
                                <tr>
                                    <td style="border-top:1px solid #e4e9ee;padding-top:22px;">

                                        <p style="margin:0;font-size:12px;line-height:1.7;color:#84909b;">
                                            Якщо ви не очікували цього запрошення,
                                            просто проігноруйте цей лист.
                                        </p>

                                    </td>
                                </tr>
                            </table>

                        </td>
                    </tr>

                    <tr>
                        <td align="center" bgcolor="#fafbfc"
                            style="padding:24px;background-color:#fafbfc;border-top:1px solid #e4e9ee;">

                            <p style="margin:0 0 8px;font-size:12px;color:#84909b;">
                                © iLearn · Інтелектуальна навчальна платформа
                            </p>

                            <a href="https://ilearn.pp.ua"
                               target="_blank"
                               style="font-size:12px;color:#344b63;text-decoration:none;">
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
