
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Exceptions;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace AiLearningPlatform.Services.Implementations;

public sealed class OpenAiCompatibleLlmService : ILlmService
{
    private readonly HttpClient _httpClient;
    private readonly AiOptions _options;

    public OpenAiCompatibleLlmService(
        HttpClient httpClient,
        IOptions<AiOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<LlmGenerationResult> GenerateAsync(
        LlmGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.UserPrompt))
            throw new ArgumentException(
                "Текст запиту не може бути порожнім.");

        // 1. Знаходимо модель за її внутрішнім ключем
        if (!_options.Models.TryGetValue(
                request.ModelKey,
                out var model))
        {
            throw new ArgumentException(
                "Вказану AI-модель не налаштовано.");
        }

        // 2. Визначаємо провайдера та його конфігурацію
        var providerName = model.Provider;

        AiProviderOptions providerOptions;

        if (providerName.Equals(
                "Gemini",
                StringComparison.OrdinalIgnoreCase))
        {
            providerOptions = _options.Gemini;
        }
        else if (providerName.Equals(
                     "OpenRouter",
                     StringComparison.OrdinalIgnoreCase))
        {
            providerOptions = _options.OpenRouter;

            // На етапі розробки дозволяємо
            // лише явно безкоштовні OpenRouter-моделі
            if (!model.ModelId.EndsWith(
                    ":free",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Для OpenRouter дозволені лише безкоштовні моделі.");
            }
        } 
        else if (providerName.Equals(
                     "OpenAI",
                     StringComparison.OrdinalIgnoreCase))
        {
            providerOptions = _options.OpenAI;
        }

        else
        {
            throw new InvalidOperationException(
                "Невідомий AI-провайдер у конфігурації.");
        }

        if (string.IsNullOrWhiteSpace(providerOptions.ApiKey))
        {
            throw new InvalidOperationException(
                $"API-ключ для {providerName} не налаштовано.");
        }

        if (!Uri.TryCreate(
                providerOptions.BaseUrl,
                UriKind.Absolute,
                out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                $"Некоректна BaseUrl для {providerName}.");
        }

        // 3. Формуємо адресу API
        var endpoint = new Uri(
            baseUri,
            "chat/completions");

        // 4. Формуємо запит до мовної моделі


        var payload = new Dictionary<string, object?>
        {
            ["model"] = model.ModelId,

            ["messages"] = new[]
            {
        new
        {
            role = "system",
            content = request.SystemPrompt
        },
        new
        {
            role = "user",
            content = request.UserPrompt
        }
    }
        };

        var maxOutputTokens = Math.Clamp(
            request.MaxOutputTokens,
            256,
            4096);

        if (providerName.Equals(
                "OpenAI",
                StringComparison.OrdinalIgnoreCase))
        {
            payload["max_completion_tokens"] = maxOutputTokens;

            payload["store"] = false;
        }
        else
        {
            payload["max_tokens"] = maxOutputTokens;
        }

        if (request.ResponseFormat != null)
        {
            payload["response_format"] = request.ResponseFormat;
        }


        if (providerName.Equals(
                "OpenAI",
                StringComparison.OrdinalIgnoreCase) &&
            model.ModelId.Equals(
                "gpt-6-luna",
                StringComparison.OrdinalIgnoreCase))
        {
            payload["reasoning_effort"] = "none";
        }

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            endpoint);

        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                providerOptions.ApiKey);

        httpRequest.Content = JsonContent.Create(payload);

        // Необов'язкові заголовки OpenRouter
        if (providerName.Equals(
                "OpenRouter",
                StringComparison.OrdinalIgnoreCase))
        {
            httpRequest.Headers.TryAddWithoutValidation(
                "HTTP-Referer",
                "https://ilearn.pp.ua");

            httpRequest.Headers.TryAddWithoutValidation(
                "X-OpenRouter-Title",
                "Ilearn");
        }

        // 5. Надсилаємо запит і вимірюємо час
        var stopwatch = Stopwatch.StartNew();

        using var response = await _httpClient.SendAsync(
            httpRequest,
            cancellationToken);

        var responseJson = await response.Content
            .ReadAsStringAsync(cancellationToken);

        stopwatch.Stop();

        // 6. Обробляємо помилки API
        if (!response.IsSuccessStatusCode)
        {
            var description = response.StatusCode switch
            {
                HttpStatusCode.Unauthorized =>
                    "Перевір правильність API-ключа.",

                HttpStatusCode.Forbidden =>
                    "Доступ до моделі заборонено.",

                HttpStatusCode.NotFound =>
                    "Модель не знайдена або недоступна.",

                HttpStatusCode.TooManyRequests =>
                    "Перевищено ліміт запитів або токенів.",

                _ => "Зовнішній API не зміг виконати запит."
            };

            throw new LlmProviderException(
                $"{providerName}: HTTP {(int)response.StatusCode}. " +
                description);
        }

        // 7. Отримуємо текст згенерованої відповіді
        try
        {
            using var document =
                JsonDocument.Parse(responseJson);

            var root = document.RootElement;

            if (!root.TryGetProperty(
                    "choices",
                    out var choices) ||
                choices.ValueKind != JsonValueKind.Array ||
                choices.GetArrayLength() == 0)
            {
                throw new LlmProviderException(
                    "Модель не повернула жодної відповіді.");
            }

            var message = choices[0].GetProperty("message");

            if (!message.TryGetProperty(
                    "content",
                    out var contentElement) ||
                contentElement.ValueKind != JsonValueKind.String)
            {
                throw new LlmProviderException(
                    "Модель повернула порожню текстову відповідь.");
            }

            var content = contentElement.GetString();

            if (string.IsNullOrWhiteSpace(content))
            {
                throw new LlmProviderException(
                    "Текст відповіді моделі порожній.");
            }

            // 8. Отримуємо статистику використання токенів
            int? promptTokens = null;
            int? completionTokens = null;

            if (root.TryGetProperty("usage", out var usage))
            {
                promptTokens = ReadTokenCount(
                    usage,
                    "prompt_tokens");

                completionTokens = ReadTokenCount(
                    usage,
                    "completion_tokens");
            }

            // 9. Повертаємо уніфікований результат
            return new LlmGenerationResult(
                Provider: providerName,
                ModelId: model.ModelId,
                Content: content,
                PromptTokens: promptTokens,
                CompletionTokens: completionTokens,
                DurationMs: stopwatch.ElapsedMilliseconds
            );
        }
        catch (JsonException)
        {
            throw new LlmProviderException(
                "Не вдалося прочитати JSON-відповідь AI-моделі.");
        }
    }

    private static int? ReadTokenCount(
        JsonElement element,
        string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(propertyName, out var value) &&
            value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out var count))
        {
            return count;
        }

        return null;
    }
}
