
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using AiLearningPlatform.Services.Interfaces;

namespace AiLearningPlatform.Services.Implementations;

public sealed class LinkLearningContentService
    : ILinkLearningContentService
{
    private const int MaxSections = 12;

    private const int MaxCombinedCharacters = 75_000;

    private static readonly TimeSpan TotalTimeout =
        TimeSpan.FromSeconds(90);

    private readonly ILinkContentFetcher _fetcher;
    private readonly IHtmlLearningContentExtractor _htmlExtractor;
    private readonly ILogger<LinkLearningContentService> _logger;

    public LinkLearningContentService(
        ILinkContentFetcher fetcher,
        IHtmlLearningContentExtractor htmlExtractor,
        ILogger<LinkLearningContentService> logger)
    {
        _fetcher = fetcher;
        _htmlExtractor = htmlExtractor;
        _logger = logger;
    }



    public async Task<PreparedLinkContent> ExtractAsync(
        string url,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeoutCts.CancelAfter(TotalTimeout);

        try
        {
            var uri = new Uri(url);

            _logger.LogInformation(
                "LINK EXTRACTION STARTED: Host={Host}, Path={Path}",
                uri.Host,
                uri.AbsolutePath);

            var result = await ExtractInternalAsync(
                url,
                timeoutCts.Token);

            _logger.LogInformation(
                "LINK EXTRACTION COMPLETED: " +
                "Kind={Kind}, Characters={Characters}, Bytes={Bytes}",
                result.Kind,
                result.Text?.Length ?? 0,
                result.Bytes?.Length ?? 0);

            return result;
        }
        catch (OperationCanceledException ex)
            when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "LINK EXTRACTION TIMEOUT");

            throw new InvalidOperationException(
                "Перевищено загальний час обробки " +
                "навчального вебресурсу.",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "LINK EXTRACTION FAILED");

            throw;
        }
    }

    private async Task<PreparedLinkContent> ExtractInternalAsync(
      string url,
      CancellationToken cancellationToken)
    {


        var resource = await _fetcher.FetchAsync(
            url,
            cancellationToken);


        if (resource.Kind is LinkResourceKind.Pdf
            or LinkResourceKind.Txt
            or LinkResourceKind.Docx)

        {
            _logger.LogInformation(
                "LINK FILE DETECTED: Kind={Kind}, Bytes={Bytes}",
                resource.Kind,
                resource.Bytes?.Length ?? 0);

            return new PreparedLinkContent(
                Kind: resource.Kind,
                Text: null,
                Bytes: resource.Bytes);
        }

        var html = resource.Html
            ?? throw new InvalidOperationException(
                "Не вдалося отримати HTML навчального ресурсу.");

        var baseUri = new Uri(url);


        var sections = FindTableOfContentsLinks(
            baseUri,
            html);

        _logger.LogInformation(
            "LINK TOC ANALYSIS: SectionsFound={Count}",
            sections.Count);

        if (sections.Count == 0)
        {
            _logger.LogInformation(
                "Learning URL processed as article: {Url}",
                url);


            return new PreparedLinkContent(
                Kind: LinkResourceKind.Html,
                Text: _htmlExtractor.Extract(url, html),
                Bytes: null);

        }

        if (sections.Count > MaxSections)
        {
            throw new InvalidOperationException(
                $"Зміст містить {sections.Count} розділів. " +
                $"За один запуск дозволено не більше " +
                $"{MaxSections}. Обери посилання " +
                "на конкретніший розділ.");
        }

        _logger.LogInformation(
            "Learning TOC detected: Url={Url}, Sections={Count}",
            url,
            sections.Count);

        var builder = new StringBuilder();
        var processedCount = 0;

        foreach (var section in sections)
        {
            _logger.LogInformation(
                "LINK SECTION FETCH STARTED: " +
                "Title={Title}, Path={Path}",
                section.Title,
                new Uri(section.Url).AbsolutePath);

            cancellationToken.ThrowIfCancellationRequested();

            var sectionHtml = await _fetcher.FetchHtmlAsync(
                section.Url,
                cancellationToken);

            var sectionText = _htmlExtractor.Extract(
                section.Url,
                sectionHtml);

            if (string.IsNullOrWhiteSpace(sectionText))
            {
                throw new InvalidOperationException(
                    $"Не вдалося отримати текст розділу " +
                    $"'{section.Title}'.");
            }

            var block =
                $"[Розділ: {section.Title}]\n" +
                sectionText.Trim() +
                "\n\n";

            if (builder.Length + block.Length >
                MaxCombinedCharacters)
            {
                throw new InvalidOperationException(
                    "Сукупний текст розділів перевищує " +
                    "допустимий обсяг. " +
                    "Вибери менший розділ документа.");
            }

            builder.Append(block);
            processedCount++;

            _logger.LogInformation(
                "Learning TOC section processed: " +
                "Section={Section}, Characters={Characters}",
                section.Title,
                sectionText.Length);
        }

        if (processedCount == 0)
        {
            throw new InvalidOperationException(
                "Не вдалося отримати текст із розділів " +
                "навчального вебресурсу.");
        }

        _logger.LogInformation(
            "Learning TOC completed: " +
            "Sections={Sections}, Characters={Characters}",
            processedCount,
            builder.Length);


        return new PreparedLinkContent(
            Kind: LinkResourceKind.Html,
            Text: builder.ToString(),
            Bytes: null);

    }

    private static List<TocSection> FindTableOfContentsLinks(
        Uri baseUri,
        string html)
    {
        var parser = new HtmlParser();
        using var document = parser.ParseDocument(html);

        var toc = document.QuerySelector(
            ".toc, #toc, .table-of-contents, " +
            "[role='doc-toc']");

        if (toc == null)
            return new List<TocSection>();

        var result = new List<TocSection>();
        var seen = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var rootPath = baseUri.AbsolutePath;
        var lastSlash = rootPath.LastIndexOf('/');

        var directoryPath = rootPath[
            ..(lastSlash + 1)];

        foreach (var link in toc.QuerySelectorAll("a[href]"))
        {
            var href = link.GetAttribute("href");

            if (string.IsNullOrWhiteSpace(href))
                continue;

            if (!Uri.TryCreate(
                    baseUri,
                    href,
                    out var candidate))
            {
                continue;
            }

            if (candidate.Scheme != Uri.UriSchemeHttps ||
                candidate.Port != 443 ||
                !candidate.Host.Equals(
                    baseUri.Host,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.IsNullOrEmpty(candidate.UserInfo))
            {
                continue;
            }

            if (!candidate.AbsolutePath.StartsWith(
                    directoryPath,
                    StringComparison.Ordinal))
            {
                continue;
            }

            if (!candidate.AbsolutePath.EndsWith(
                    ".html",
                    StringComparison.OrdinalIgnoreCase) &&
                !candidate.AbsolutePath.EndsWith(
                    ".htm",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (candidate.AbsolutePath.Equals(
                    baseUri.AbsolutePath,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var cleanUri = new UriBuilder(candidate)
            {
                Fragment = "",
                Query = ""
            }.Uri;

            if (!seen.Add(cleanUri.AbsoluteUri))
                continue;

            var title = Regex.Replace(
                link.TextContent,
                @"\s+",
                " ").Trim();

            if (title.Length == 0)
                title = $"Розділ {result.Count + 1}";

            result.Add(new TocSection(
                Title: title,
                Url: cleanUri.AbsoluteUri));
        }

        return result;
    }

    private sealed record TocSection(
        string Title,
        string Url);
}
