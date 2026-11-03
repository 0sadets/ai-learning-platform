
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using AiLearningPlatform.Services.Interfaces;
using SmartReader;

namespace AiLearningPlatform.Services.Implementations;

public sealed class HtmlLearningContentExtractor
    : IHtmlLearningContentExtractor
{
    private const int MinContentCharacters = 300;

    public string Extract(string url, string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            throw new InvalidOperationException(
                "HTML-сторінка не містить тексту.");
        }

        // Основний спосіб: SmartReader.
        var article = new Reader(url, html).GetArticle();

        if (article.IsReadable &&
            !string.IsNullOrWhiteSpace(article.TextContent))
        {
            var articleText = Normalize(article.TextContent);

            if (articleText.Length >= MinContentCharacters)
                return articleText;
        }

        // Резервний спосіб: AngleSharp.
        var parser = new HtmlParser();
        var document = parser.ParseDocument(html);


        var root =
            document.QuerySelector("article") ??
            document.QuerySelector("main") ??
            document.QuerySelector("[role='main']") ??
            document.QuerySelector("#docContent") ??
            document.QuerySelector(".sect1") ??
            document.QuerySelector(".chapter") ??
            document.Body;


        if (root == null)
        {
            throw new InvalidOperationException(
                "Не вдалося визначити навчальний " +
                "вміст вебсторінки.");
        }


        foreach (var element in root.QuerySelectorAll(
                     "script, style, nav, aside, footer, header, " +
                     "form, noscript, svg, iframe, " +
                     ".toc, .navheader, .navfooter, " +
                     ".footer, .header, .copyright"))
        {
            element.Remove();
        }


        var builder = new StringBuilder();

        foreach (var element in root.QuerySelectorAll(
                     "h1, h2, h3, h4, p, li, pre, blockquote, tr"))
        {
            string text;

            if (element.LocalName == "tr")
            {
                text = string.Join(
                    " | ",
                    element.QuerySelectorAll("th, td")
                        .Select(x => x.TextContent.Trim())
                        .Where(x => x.Length > 0));
            }
            else
            {
                text = element.TextContent.Trim();
            }

            if (string.IsNullOrWhiteSpace(text))
                continue;

            builder.AppendLine(text);
            builder.AppendLine();
        }

        var result = Normalize(builder.ToString());

        if (result.Length < MinContentCharacters)
        {
            throw new InvalidOperationException(
                "Не вдалося виділити достатньо " +
                "навчального тексту з вебсторінки. " +
                "Можливо, сайт завантажує вміст через JavaScript.");
        }

        return result;
    }

    private static string Normalize(string text)
    {
        var normalized = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Replace('\u00A0', ' ');

        normalized = Regex.Replace(
            normalized,
            @"[ \t]+",
            " ");

        normalized = Regex.Replace(
            normalized,
            @"\n{3,}",
            "\n\n");

        return normalized.Trim();
    }
}
