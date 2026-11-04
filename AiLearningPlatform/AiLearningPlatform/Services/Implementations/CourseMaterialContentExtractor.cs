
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
    private readonly ILogger<CourseMaterialContentExtractor> _logger;
    private readonly ILinkLearningContentService  _linkLearningContentService;
    private readonly ILinkMaterialSnapshotStore _linkSnapshotStore;

    public CourseMaterialContentExtractor(
        IFileStorageService fileStorageService,
        ITextChunkingService chunkingService,
        IOptions<AiContentProcessingOptions> options,
        ILogger<CourseMaterialContentExtractor> logger,
       ILinkLearningContentService linkLearningContentService,
       ILinkMaterialSnapshotStore linkSnapshotStore)
    {
        _fileStorageService = fileStorageService;
        _chunkingService = chunkingService;
        _options = options.Value;
        _logger = logger;
        _linkLearningContentService = linkLearningContentService;
        _linkSnapshotStore = linkSnapshotStore;
    }


    public async Task RefreshLinkSnapshotAsync(
        CourseMaterial material,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(material);

        if (material.Type != CourseMaterialType.Link)
        {
            throw new ArgumentException(
                "Оновлення вебвмісту доступне " +
                "лише для матеріалів типу Link.");
        }

        await _linkSnapshotStore.GetOrCreateTextAsync(
            material,
            ct => ExtractLinkTextAsync(
                material,
                ct),
            cancellationToken,
            forceRefresh: true);
    }

    public async Task<ExtractedCourseMaterial> ExtractAsync(
        CourseMaterial material,
        CancellationToken cancellationToken = default,
        PdfPageRangeDto? pdfPageRange = null)

    {
        ArgumentNullException.ThrowIfNull(material);


        if (pdfPageRange != null)
        {
            var extension = Path.GetExtension(
                material.OriginalFileName ??
                material.StorageKey ??
                string.Empty);

            if (material.Type != CourseMaterialType.File ||
                !extension.Equals(
                    ".pdf",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Діапазон сторінок можна вказувати " +
                    "лише для PDF-матеріалів.");
            }
        }


        cancellationToken.ThrowIfCancellationRequested();

        // 1. Отримуємо текст залежно від типу
        var text = material.Type switch
        {
            CourseMaterialType.Text =>
                GetTextContent(material),

            CourseMaterialType.File =>
                await ExtractFileTextAsync(
                    material,
                    cancellationToken,
                    pdfPageRange),



            CourseMaterialType.Link =>
                await _linkSnapshotStore.GetOrCreateTextAsync(
                    material,
                    ct => ExtractLinkTextAsync(
                        material,
                        ct),
                    cancellationToken),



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



    private async Task<string> ExtractLinkTextAsync(
        CourseMaterial material,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(material.Url))
        {
            throw new InvalidOperationException(
                "Навчальний матеріал не містить посилання.");
        }

        var resource = await _linkLearningContentService.ExtractAsync(
            material.Url,
            cancellationToken);

        string text;

        switch (resource.Kind)
        {
            case LinkResourceKind.Html:
                {
                    text = resource.Text
                        ?? throw new InvalidOperationException(
                            "Не вдалося отримати текст HTML-сторінки.");

                    break;
                }

            case LinkResourceKind.Pdf:
                {
                    var bytes = resource.Bytes
                        ?? throw new InvalidOperationException(
                            "Не вдалося отримати PDF-документ.");

                    text = ExtractPdfText(
                        bytes,
                        cancellationToken,
                        pdfPageRange: null);

                    break;
                }

            case LinkResourceKind.Docx:
                {
                    var bytes = resource.Bytes
                        ?? throw new InvalidOperationException(
                            "Не вдалося отримати DOCX-документ.");

                    try
                    {
                        text = ExtractDocxText(
                            bytes,
                            cancellationToken);
                    }
                    catch (Exception ex)
                        when (ex is not OperationCanceledException
                                 and not OutOfMemoryException)
                    {
                        throw new InvalidOperationException(
                            "Не вдалося прочитати DOCX-документ. " +
                            "Перевір його формат і цілісність.",
                            ex);
                    }

                    break;
                }

            case LinkResourceKind.Txt:
                {
                    var bytes = resource.Bytes
                        ?? throw new InvalidOperationException(
                            "Не вдалося отримати TXT-документ.");

                    text = await ExtractTxtTextAsync(
                        bytes,
                        cancellationToken);

                    break;
                }

            default:
                throw new NotSupportedException(
                    "Непідтримуваний тип навчального ресурсу.");
        }

        if (text.Length > _options.MaxTextCharacters)
        {
            throw new InvalidOperationException(
                "Навчальний текст вебресурсу " +
                "перевищує допустимий обсяг.");
        }

        _logger.LogInformation(
            "AI LINK MATERIAL EXTRACTED: " +
            "MaterialId={MaterialId}, " +
            "Kind={Kind}, Characters={Characters}",
            material.Id,
            resource.Kind,
            text.Length);

        return text;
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
        CancellationToken cancellationToken,
        PdfPageRangeDto? pdfPageRange)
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
                    cancellationToken,
                    pdfPageRange),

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
        CancellationToken cancellationToken,
        PdfPageRangeDto? pdfPageRange)
    {
        using var stream = new MemoryStream(
            bytes,
            writable: false);

        using var document = PdfDocument.Open(stream);

        if (pdfPageRange != null)
        {
            return ExtractSelectedPdfPages(
                document,
                pdfPageRange,
                cancellationToken);
        }


        if (_options.MaxPdfPages <= 0 ||
            _options.MaxChunksPerMaterial <= 0 ||
            _options.MaxTextCharacters <= 0 ||
            _options.ChunkSizeChars <= _options.ChunkOverlapChars)
        {
            throw new InvalidOperationException(
                "Некоректні налаштування обробки PDF.");
        }

        var totalPages = document.NumberOfPages;

        if (totalPages == 0)
        {
            throw new InvalidOperationException(
                "PDF не містить сторінок.");
        }

        // Максимальна кількість сторінок,
        // які перевіряємо в одному проході.
        var pagesToInspect = Math.Min(
            totalPages,
            _options.MaxPdfPages);

        var extractedPages =
            new List<(int Number, string Text)>();

        // Рівномірно переглядаємо документ,
        // а не обмежуємося першими сторінками.
        for (var i = 0; i < pagesToInspect; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pageNumber =
                (int)Math.Floor(
                    (i + 0.5) * totalPages / pagesToInspect) + 1;

            pageNumber = Math.Clamp(
                pageNumber,
                1,
                totalPages);

            var page = document.GetPage(pageNumber);

            var pageText = ContentOrderTextExtractor.GetText(
                page,
                addDoubleNewline: true);

            if (string.IsNullOrWhiteSpace(pageText))
                continue;

            extractedPages.Add((
                pageNumber,
                pageText.Trim()));
        }

        if (extractedPages.Count == 0)
        {
            throw new InvalidOperationException(
                "PDF не містить доступного тексту. " +
                "Можливо, документ є сканованим.");
        }

        // Консервативний бюджет, щоб не перевищувати
        // обмеження поточного chunking.
        // Це оцінка, а не математична гарантія
        // для документів із нестандартною версткою.
        var approximateChunkBudget =
            (long)_options.MaxChunksPerMaterial *
            Math.Max(
                1,
                _options.ChunkSizeChars -
                _options.ChunkOverlapChars) / 2;

        var textBudget = (int)Math.Min(
            _options.MaxTextCharacters,
            approximateChunkBudget);

        var totalAvailableCharacters =
            extractedPages.Sum(x => (long)x.Text.Length + 32);

        var pagesToSelect = extractedPages.Count;

        if (totalAvailableCharacters > textBudget)
        {
            var averagePageLength =
                extractedPages.Average(
                    x => x.Text.Length + 32);

            pagesToSelect = Math.Clamp(
                (int)Math.Floor(
                    textBudget / averagePageLength),
                1,
                extractedPages.Count);
        }

        var builder = new StringBuilder();
        var includedPages = 0;

        for (var i = 0; i < pagesToSelect; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Рівномірна вибірка з доступних сторінок.
            var index = (int)Math.Floor(
                (i + 0.5) *
                extractedPages.Count /
                pagesToSelect);

            index = Math.Clamp(
                index,
                0,
                extractedPages.Count - 1);

            var selectedPage = extractedPages[index];

            var value =
                $"[Сторінка {selectedPage.Number}]\n" +
                selectedPage.Text + "\n\n";

            // Не обрізаємо текст сторінки посеред речення.
            if (builder.Length + value.Length > textBudget)
                continue;

            builder.Append(value);
            includedPages++;
        }

        if (builder.Length == 0)
        {
            throw new InvalidOperationException(
                "Не вдалося відібрати текст PDF " +
                "в межах допустимого обсягу.");
        }

        if (includedPages < totalPages)
        {
            _logger.LogWarning(
                "AI PDF partial extraction: " +
                "TotalPages={TotalPages}, " +
                "InspectedPages={InspectedPages}, " +
                "SelectedPages={SelectedPages}, " +
                "Characters={Characters}",
                totalPages,
                extractedPages.Count,
                includedPages,
                builder.Length);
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



    private string ExtractSelectedPdfPages(
        PdfDocument document,
        PdfPageRangeDto range,
        CancellationToken cancellationToken)
    {
        var totalPages = document.NumberOfPages;

        if (range.StartPage < 1 ||
            range.EndPage < range.StartPage ||
            range.EndPage > totalPages)
        {
            throw new ArgumentException(
                $"Некоректний діапазон PDF-сторінок. " +
                $"Документ містить {totalPages} сторінок.");
        }

        var selectedPagesCount =
            (long)range.EndPage - range.StartPage + 1;

        if (_options.MaxPdfPages <= 0 ||
            selectedPagesCount > _options.MaxPdfPages)
        {
            throw new InvalidOperationException(
                $"За одну генерацію дозволено обробити " +
                $"не більше {_options.MaxPdfPages} PDF-сторінок.");
        }

        var builder = new StringBuilder();

        for (var pageNumber = range.StartPage;
             pageNumber <= range.EndPage;
             pageNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var page = document.GetPage(pageNumber);

            var pageText = ContentOrderTextExtractor.GetText(
                page,
                addDoubleNewline: true);

            if (string.IsNullOrWhiteSpace(pageText))
                continue;

            AppendWithLimit(
                builder,
                $"[Сторінка {pageNumber}]\n" +
                pageText.Trim() + "\n\n");
        }

        if (builder.Length == 0)
        {
            throw new InvalidOperationException(
                "Вибрані PDF-сторінки не містять " +
                "доступного для обробки тексту.");
        }

        return builder.ToString();
    }

}
