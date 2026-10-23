
using System.Text;
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Interfaces;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace AiLearningPlatform.Services.Implementations;

public sealed class CourseMaterialContentExtractor
    : ICourseMaterialContentExtractor
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ITextChunkingService _chunkingService;
    private readonly AiContentProcessingOptions _options;

    public CourseMaterialContentExtractor(
        IFileStorageService fileStorageService,
        ITextChunkingService chunkingService,
        IOptions<AiContentProcessingOptions> options)
    {
        _fileStorageService = fileStorageService;
        _chunkingService = chunkingService;
        _options = options.Value;
    }

    public async Task<ExtractedCourseMaterial> ExtractAsync(
        CourseMaterial material,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(material);

        cancellationToken.ThrowIfCancellationRequested();

        // 1. Отримуємо текст залежно від типу
        var text = material.Type switch
        {
            CourseMaterialType.Text =>
                GetTextContent(material),

            CourseMaterialType.File =>
                await ExtractFileTextAsync(
                    material,
                    cancellationToken),

            CourseMaterialType.Link =>
                throw new NotSupportedException(
                    "Генерація тестів за посиланнями " +
                    "поки не підтримується."),

            _ => throw new NotSupportedException(
                "Невідомий тип навчального матеріалу.")
        };

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException(
                $"Матеріал '{material.Title}' " +
                "не містить тексту для обробки.");
        }

        // 2. Розбиваємо отриманий текст на chunks
        var result = _chunkingService.Split(
            text,
            cancellationToken);

        // 3. Повертаємо результат
        return new ExtractedCourseMaterial(
            MaterialId: material.Id,
            Title: material.Title,
            Type: material.Type,
            CharacterCount: result.CharacterCount,
            Chunks: result.Chunks
        );
    }

    private static string GetTextContent(
        CourseMaterial material)
    {
        if (string.IsNullOrWhiteSpace(material.TextContent))
        {
            throw new InvalidOperationException(
                "Текстовий матеріал порожній.");
        }

        return material.TextContent;
    }

    private async Task<string> ExtractFileTextAsync(
        CourseMaterial material,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(material.StorageKey))
        {
            throw new InvalidOperationException(
                "Для матеріалу не знайдено файл у сховищі.");
        }

        // Перевіряємо метадані перед завантаженням
        if (material.FileSize > _options.MaxFileBytes)
        {
            throw new InvalidOperationException(
                "Розмір файлу перевищує допустимий.");
        }

        // Визначаємо формат файлу
        var fileName =
            material.OriginalFileName ?? material.StorageKey;

        var extension = Path.GetExtension(fileName)
            .ToLowerInvariant();

        if (extension is not (".pdf" or ".docx" or ".txt"))
        {
            throw new NotSupportedException(
                $"Формат '{extension}' не підтримується " +
                "для AI-обробки.");
        }

        // Завантажуємо фактичний вміст із R2
        var bytes = await _fileStorageService.DownloadAsync(
            material.StorageKey,
            cancellationToken);

        if (bytes.Length == 0)
        {
            throw new InvalidOperationException(
                "Завантажений файл порожній.");
        }

        if (bytes.LongLength > _options.MaxFileBytes)
        {
            throw new InvalidOperationException(
                "Розмір файлу перевищує допустимий.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return extension switch
            {
                ".pdf" => ExtractPdfText(
                    bytes,
                    cancellationToken),

                ".docx" => ExtractDocxText(
                    bytes,
                    cancellationToken),

                ".txt" => await ExtractTxtTextAsync(
                    bytes,
                    cancellationToken),

                _ => throw new NotSupportedException()
            };
        }
        catch (Exception ex)
            when (ex is not InvalidOperationException
                     and not OperationCanceledException
                     and not OutOfMemoryException)
        {
            throw new InvalidOperationException(
                "Не вдалося прочитати навчальний файл. " +
                "Перевір його формат і цілісність.",
                ex);
        }
    }

    // =========================
    // PDF
    // =========================

    private string ExtractPdfText(
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(
            bytes,
            writable: false);

        using var document = PdfDocument.Open(stream);

        if (_options.MaxPdfPages <= 0)
        {
            throw new InvalidOperationException(
                "Некоректне обмеження кількості PDF-сторінок.");
        }

        if (document.NumberOfPages > _options.MaxPdfPages)
        {
            throw new InvalidOperationException(
                $"PDF містить більше " +
                $"{_options.MaxPdfPages} сторінок.");
        }

        var builder = new StringBuilder();

        foreach (var page in document.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pageText =
                ContentOrderTextExtractor.GetText(
                    page,
                    addDoubleNewline: true);

            if (string.IsNullOrWhiteSpace(pageText))
                continue;

            // Залишаємо позначку сторінки
            AppendWithLimit(
                builder,
                $"[Сторінка {page.Number}]\n" +
                pageText.Trim() + "\n\n");
        }

        if (builder.Length == 0)
        {
            throw new InvalidOperationException(
                "PDF не містить доступного тексту. " +
                "Можливо, документ складається зі сканованих сторінок.");
        }

        return builder.ToString();
    }

    // =========================
    // DOCX
    // =========================

    private string ExtractDocxText(
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(
            bytes,
            writable: false);

        using var document =
            WordprocessingDocument.Open(
                stream,
                isEditable: false);

        var body =
            document.MainDocumentPart?
                .Document?
                .Body;

        if (body == null)
        {
            throw new InvalidOperationException(
                "DOCX не містить основного текстового документа.");
        }

        var builder = new StringBuilder();

        foreach (var paragraph in body.Descendants<Paragraph>())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var paragraphText = paragraph.InnerText;

            if (string.IsNullOrWhiteSpace(paragraphText))
                continue;

            AppendWithLimit(
                builder,
                paragraphText.Trim() + "\n\n");
        }

        return builder.ToString();
    }

    // =========================
    // TXT
    // =========================

    private static async Task<string> ExtractTxtTextAsync(
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(
            bytes,
            writable: false);

        // UTF-8, із розпізнаванням BOM
        using var reader = new StreamReader(
            stream,
            new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false,
                throwOnInvalidBytes: true),
            detectEncodingFromByteOrderMarks: true);

        return await reader.ReadToEndAsync(
            cancellationToken);
    }

    // =========================
    // ОБМЕЖЕННЯ ТЕКСТУ
    // =========================

    private void AppendWithLimit(
        StringBuilder builder,
        string value)
    {
        if (builder.Length + value.Length >
            _options.MaxTextCharacters)
        {
            throw new InvalidOperationException(
                "Навчальний документ містить забагато тексту " +
                "для поточних налаштувань обробки.");
        }

        builder.Append(value);
    }
}
