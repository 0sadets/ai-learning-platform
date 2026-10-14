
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
                <h2>Вас запросили на курс</h2>

                <p>
                    {safeInviterName} запрошує вас приєднатися
                    до курсу <strong>{safeCourseTitle}</strong>.
                </p>

                <p>
                    <a href="{safeUrl}">
                        Переглянути запрошення
                    </a>
                </p>

                <p>
                    Якщо ви не очікували цього запрошення,
                    просто проігноруйте цей лист.
                </p>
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
