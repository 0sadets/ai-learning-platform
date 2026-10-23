
using System.Text.RegularExpressions;
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace AiLearningPlatform.Services.Implementations;

public sealed class TextChunkingService : ITextChunkingService
{
    private readonly AiContentProcessingOptions _options;

    private static readonly char[] SentenceBoundaries =
        ['\n', '.', '!', '?', ';'];

    public TextChunkingService(
        IOptions<AiContentProcessingOptions> options)
    {
        _options = options.Value;
    }

    public TextChunkingResult Split(
        string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException(
                "Навчальний матеріал не містить тексту.");
        }

        ValidateOptions();

        // 1. Нормалізуємо текст
        var normalizedText = NormalizeText(text);

        if (normalizedText.Length == 0)
        {
            throw new InvalidOperationException(
                "Після очищення матеріал не містить тексту.");
        }

        if (normalizedText.Length > _options.MaxTextCharacters)
        {
            throw new InvalidOperationException(
                "Навчальний матеріал містить забагато тексту " +
                "для поточних налаштувань обробки.");
        }

        // 2. Розбиваємо на фрагменти
        var chunks = new List<TextChunk>();

        var chunkSize = _options.ChunkSizeChars;
        var overlap = _options.ChunkOverlapChars;

        var start = 0;

        while (start < normalizedText.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var end = Math.Min(
                start + chunkSize,
                normalizedText.Length);

            // Якщо це не останній фрагмент,
            // намагаємося знайти природну межу

            if (end < normalizedText.Length)
            {
                var minBoundary = start +
                    (int)(chunkSize * 0.65);

                var searchCount = end - minBoundary;

                if (searchCount > 0)
                {
                    // Спочатку шукаємо кінець речення
                    var boundary = normalizedText.LastIndexOfAny(
                        SentenceBoundaries,
                        end - 1,
                        searchCount);

                    if (boundary >= minBoundary)
                    {
                        end = boundary + 1;
                    }
                    else
                    {
                        // Якщо речення надто довге,
                        // намагаємося завершити фрагмент
                        // хоча б після повного слова
                        var space = normalizedText.LastIndexOf(
                            ' ',
                            end - 1,
                            searchCount);

                        if (space >= minBoundary)
                        {
                            end = space + 1;
                        }
                    }
                }
            }

            // Не включаємо зайві пробіли
            // на початку та в кінці фрагмента
            var effectiveStart = start;
            var effectiveEnd = end;

            while (effectiveStart < effectiveEnd &&
                   char.IsWhiteSpace(
                       normalizedText[effectiveStart]))
            {
                effectiveStart++;
            }

            while (effectiveEnd > effectiveStart &&
                   char.IsWhiteSpace(
                       normalizedText[effectiveEnd - 1]))
            {
                effectiveEnd--;
            }

            if (effectiveStart < effectiveEnd)
            {
                var chunkText = normalizedText[
                    effectiveStart..effectiveEnd];

                chunks.Add(new TextChunk(
                    Index: chunks.Count + 1,
                    StartOffset: effectiveStart,
                    EndOffset: effectiveEnd,
                    Text: chunkText));

                if (chunks.Count > _options.MaxChunksPerMaterial)
                {
                    throw new InvalidOperationException(
                        "Матеріал перевищує допустиму " +
                        "кількість текстових фрагментів.");
                }
            }

            if (end >= normalizedText.Length)
                break;

            // 3. Починаємо наступний фрагмент
            // трохи раніше — створюємо overlap

            var nextStart = Math.Max(
                start + 1,
                end - overlap);

            // Якщо overlap потрапив усередину слова,
            // зміщуємо початок назад до межі слова
            if (nextStart < normalizedText.Length &&
                nextStart > 0 &&
                IsWordCharacter(normalizedText[nextStart - 1]) &&
                IsWordCharacter(normalizedText[nextStart]))
            {
                while (nextStart > start + 1 &&
                       IsWordCharacter(normalizedText[nextStart - 1]))
                {
                    nextStart--;
                }
            }

            start = nextStart;

        }

        return new TextChunkingResult(
            CharacterCount: normalizedText.Length,
            Chunks: chunks);
    }

    private static bool IsWordCharacter(char character)
    {
        return char.IsLetterOrDigit(character)
            || character is '\'' or '’' or '-';
    }

    private void ValidateOptions()
    {
        if (_options.ChunkSizeChars < 500 ||
            _options.ChunkOverlapChars < 0 ||
            _options.ChunkOverlapChars >=
                _options.ChunkSizeChars / 2 ||
            _options.MaxTextCharacters <= 0 ||
            _options.MaxChunksPerMaterial <= 0)
        {
            throw new InvalidOperationException(
                "Некоректні налаштування AI chunking.");
        }
    }

    private static string NormalizeText(string text)
    {
        var normalized = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Replace('\u00A0', ' ');

        // Прибираємо повторювані пробіли і табуляцію
        normalized = Regex.Replace(
            normalized,
            @"[ \t]+",
            " ");

        // Залишаємо не більше одного порожнього
        // рядка між абзацами
        normalized = Regex.Replace(
            normalized,
            @"\n{3,}",
            "\n\n");

        return normalized.Trim();
    }
}
