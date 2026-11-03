
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using AiLearningPlatform.Infrastructure.Options;
using Microsoft.Extensions.Options;
using System.Text;
using AiLearningPlatform.Services.Interfaces;

namespace AiLearningPlatform.Services.Implementations.Links;

public sealed class LinkContentFetcher : ILinkContentFetcher
{

    private const int MaxHtmlBytes = 2 * 1024 * 1024;
    private const int MaxTxtBytes = 2 * 1024 * 1024;

    private static readonly TimeSpan DownloadTimeout =
        TimeSpan.FromSeconds(20);

    private readonly HttpClient _httpClient;
    private readonly AiContentProcessingOptions _options;

    public LinkContentFetcher(
        HttpClient httpClient,
        IOptions<AiContentProcessingOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }



    public async Task<string> FetchHtmlAsync(
        string url,
        CancellationToken cancellationToken = default)
    {
        var resource = await FetchAsync(
            url,
            cancellationToken);

        if (resource.Kind != LinkResourceKind.Html ||
            resource.Html == null)
        {
            throw new NotSupportedException(
                "Підрозділ вебресурсу повинен бути HTML-сторінкою.");
        }

        return resource.Html;
    }

    public async Task<FetchedLinkResource> FetchAsync(
        string url,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            url.Length > 2048 ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            uri.Port != 443 ||
            uri.HostNameType != UriHostNameType.Dns ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new ArgumentException(
                "Для AI-обробки потрібне коректне " +
                "публічне HTTPS-посилання.",
                nameof(url));
        }

        using var timeoutCts =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeoutCts.CancelAfter(DownloadTimeout);

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                uri);

            request.Headers.Accept.ParseAdd(
                "text/html, application/xhtml+xml, " +
                "application/pdf, text/plain, " +
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document, " +
                "application/octet-stream;q=0.5");


            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);

            if ((int)response.StatusCode is >= 300 and < 400)
            {
                throw new InvalidOperationException(
                    "Ресурс перенаправляє на іншу адресу. " +
                    "Поки що вкажи кінцеве HTTPS-посилання.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Не вдалося завантажити навчальний ресурс. " +
                    $"HTTP {(int)response.StatusCode}.");
            }

            var mediaType =
                response.Content.Headers.ContentType?.MediaType;

            var kind = DetectResourceKind(
                mediaType,
                uri);


            var maxBytes = kind switch
            {
                LinkResourceKind.Html => MaxHtmlBytes,
                LinkResourceKind.Txt => MaxTxtBytes,

                LinkResourceKind.Pdf or LinkResourceKind.Docx =>
                    _options.MaxFileBytes,

                _ => throw new NotSupportedException()
            };


            if (maxBytes <= 0)
            {
                throw new InvalidOperationException(
                    "Некоректний ліміт розміру навчального документа.");
            }

            if (response.Content.Headers.ContentLength
                is long contentLength &&
                contentLength > maxBytes)
            {
                throw new InvalidOperationException(
                    $"Документ перевищує допустимий розмір " +
                    $"{maxBytes / 1024 / 1024} МБ.");
            }

            await using var source =
                await response.Content.ReadAsStreamAsync(
                    timeoutCts.Token);

            using var buffer = new MemoryStream();

            var chunk = new byte[81920];

            while (true)
            {
                var read = await source.ReadAsync(
                    chunk.AsMemory(),
                    timeoutCts.Token);

                if (read == 0)
                    break;

                if (buffer.Length + read > maxBytes)
                {
                    throw new InvalidOperationException(
                        "Документ перевищує допустимий " +
                        "розмір для AI-обробки.");
                }

                await buffer.WriteAsync(
                    chunk.AsMemory(0, read),
                    timeoutCts.Token);
            }

            var bytes = buffer.ToArray();

            if (bytes.Length == 0)
            {
                throw new InvalidOperationException(
                    "Завантажений документ порожній.");
            }

            if (kind == LinkResourceKind.Pdf &&
                (bytes.Length < 5 ||
                 !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8)))
            {
                throw new InvalidOperationException(
                    "Сервер повернув дані, які не є PDF-документом.");
            }

            if (kind == LinkResourceKind.Html)
            {
                var charset = response.Content.Headers
                    .ContentType?.CharSet?
                    .Trim('"', '\'');

                var html = DecodeHtml(bytes, charset);

                return new FetchedLinkResource(
                    LinkResourceKind.Html,
                    Html: html,
                    Bytes: null);
            }

            return new FetchedLinkResource(
                Kind: kind,
                Html: null,
                Bytes: bytes);
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException(
                "Перевищено час завантаження навчального ресурсу.");
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                "Не вдалося отримати навчальний матеріал " +
                "за вказаним посиланням.",
                ex);
        }
    }


    private static LinkResourceKind DetectResourceKind(
        string? mediaType,
        Uri uri)
    {
        var type = mediaType?.Trim().ToLowerInvariant();

        return type switch
        {
            "text/html" or "application/xhtml+xml" =>
                LinkResourceKind.Html,

            "application/pdf" or "application/x-pdf" =>
                LinkResourceKind.Pdf,

            "text/plain" =>
                LinkResourceKind.Txt,

            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" =>
                LinkResourceKind.Docx,

            "application/octet-stream"
                when uri.AbsolutePath.EndsWith(
                    ".pdf",
                    StringComparison.OrdinalIgnoreCase) =>
                LinkResourceKind.Pdf,

            "application/octet-stream"
                when uri.AbsolutePath.EndsWith(
                    ".txt",
                    StringComparison.OrdinalIgnoreCase) =>
                LinkResourceKind.Txt,

            "application/octet-stream"
                when uri.AbsolutePath.EndsWith(
                    ".docx",
                    StringComparison.OrdinalIgnoreCase) =>
                LinkResourceKind.Docx,

            _ => throw new NotSupportedException(
                $"Тип документа '{mediaType ?? "невідомий"}' " +
                "поки не підтримується. " +
                "Дозволені HTML, PDF, TXT та DOCX.")
        };
    }

    private static string DecodeHtml(
        byte[] bytes,
        string? charset)
    {
        var encoding = Encoding.UTF8;

        if (!string.IsNullOrWhiteSpace(charset))
        {
            try
            {
                encoding = Encoding.GetEncoding(charset);
            }
            catch (ArgumentException)
            {
                throw new NotSupportedException(
                    $"Кодування '{charset}' " +
                    "поки не підтримується.");
            }
        }

        using var stream = new MemoryStream(
            bytes,
            writable: false);

        using var reader = new StreamReader(
            stream,
            encoding,
            detectEncodingFromByteOrderMarks: true);

        return reader.ReadToEnd();
    }

    public static SocketsHttpHandler CreateSafeHandler()
    {
        return new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,

            AutomaticDecompression =
                DecompressionMethods.GZip |
                DecompressionMethods.Deflate |
                DecompressionMethods.Brotli,

            ConnectTimeout = TimeSpan.FromSeconds(8),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 4,

            ConnectCallback = ConnectToPublicAddressAsync
        };
    }

    private static async ValueTask<Stream>
        ConnectToPublicAddressAsync(
            SocketsHttpConnectionContext context,
            CancellationToken cancellationToken)
    {
        var endpoint = context.DnsEndPoint;

        var addresses = await Dns.GetHostAddressesAsync(
            endpoint.Host,
            cancellationToken);

        if (addresses.Length == 0 ||
            addresses.Any(x => !IsPublicAddress(x)))
        {
            throw new HttpRequestException(
                "Адреса веде до недозволеної мережі.");
        }

        foreach (var address in addresses.OrderBy(x =>
                     x.AddressFamily == AddressFamily.InterNetwork
                         ? 0
                         : 1))
        {
            var socket = new Socket(
                address.AddressFamily,
                SocketType.Stream,
                ProtocolType.Tcp);

            try
            {
                await socket.ConnectAsync(
                    new IPEndPoint(address, endpoint.Port),
                    cancellationToken);

                return new NetworkStream(
                    socket,
                    ownsSocket: true);
            }
            catch (SocketException)
            {
                socket.Dispose();
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        throw new HttpRequestException(
            "Не вдалося встановити з'єднання " +
            "з публічним сервером.");
    }

    private static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (IPAddress.IsLoopback(address))
            return false;

        var bytes = address.GetAddressBytes();

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var a = bytes[0];
            var b = bytes[1];
            var c = bytes[2];

            if (a == 0 || a == 10 || a == 127 || a >= 224)
                return false;

            if (a == 100 && b is >= 64 and <= 127)
                return false;

            if (a == 169 && b == 254)
                return false;

            if (a == 172 && b is >= 16 and <= 31)
                return false;

            if (a == 192 &&
                (b == 168 ||
                 b == 0 ||
                 b == 88 && c == 99))
                return false;

            if (a == 198 &&
                (b is 18 or 19 ||
                 b == 51 && c == 100))
                return false;

            if (a == 203 && b == 0 && c == 113)
                return false;

            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if ((bytes[0] & 0xE0) != 0x20)
                return false;

            if (bytes[0] == 0x20 && bytes[1] == 0x02)
                return false;

            if (bytes[0] == 0x20 && bytes[1] == 0x01 &&
                bytes[2] == 0 && bytes[3] == 0)
                return false;

            if (bytes[0] == 0x20 && bytes[1] == 0x01 &&
                bytes[2] == 0x0D && bytes[3] == 0xB8)
                return false;

            return true;
        }

        return false;
    }
}
