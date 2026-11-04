
using System.Security.Cryptography;
using System.Text;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class LinkMaterialSnapshotStore<TDbContext>
    : ILinkMaterialSnapshotStore
    where TDbContext : DbContext
{
    private readonly TDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<LinkMaterialSnapshotStore<TDbContext>>
        _logger;

    private static readonly UTF8Encoding Utf8 =
        new UTF8Encoding(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    public LinkMaterialSnapshotStore(
        TDbContext db,
        IFileStorageService storage,
        ILogger<LinkMaterialSnapshotStore<TDbContext>> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }


    public async Task<string> GetOrCreateTextAsync(
        CourseMaterial material,
        Func<CancellationToken, Task<string>> extractText,
        CancellationToken cancellationToken = default,
        bool forceRefresh = false)

    {
        ArgumentNullException.ThrowIfNull(material);
        ArgumentNullException.ThrowIfNull(extractText);

        if (material.Type != CourseMaterialType.Link ||
            string.IsNullOrWhiteSpace(material.Url))
        {
            throw new ArgumentException(
                "Знімок можна створити лише " +
                "для матеріалу типу Link.");
        }

        var sourceUrl = material.Url;

        // 1. Шукаємо знімок саме цього URL.
        var snapshot = await _db
            .Set<CourseMaterialContentSnapshot>()
            .AsNoTracking()
            .Where(x =>
                x.CourseMaterialId == material.Id &&
                x.SourceUrl == sourceUrl)
            .OrderByDescending(x => x.FetchedAtUtc)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (snapshot != null && !forceRefresh)
        {
            var storedBytes = await _storage.DownloadAsync(
                snapshot.StorageKey,
                cancellationToken);

            var actualHash = CalculateSha256(storedBytes);

            if (!string.Equals(
                    actualHash,
                    snapshot.ContentSha256,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Контрольна сума знімка " +
                    "навчального матеріалу не збігається.");
            }

            _logger.LogInformation(
                "LINK SNAPSHOT REUSED: " +
                "MaterialId={MaterialId}, SnapshotId={SnapshotId}",
                material.Id,
                snapshot.Id);

            return Utf8.GetString(storedBytes);
        }

        // 2. Знімка немає — виконуємо вже
        // реалізоване HTML/PDF/TXT extraction.
        var text = await extractText(cancellationToken);

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException(
                "Вебресурс не містить навчального тексту.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var bytes = Utf8.GetBytes(text);


        var newHash = CalculateSha256(bytes);

        // Якщо оновлюємо матеріал, але його
        // вміст не змінився, нова версія не потрібна.
        if (forceRefresh &&
            snapshot != null &&
            string.Equals(
                snapshot.ContentSha256,
                newHash,
                StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation(
                "LINK SNAPSHOT UNCHANGED: " +
                "MaterialId={MaterialId}, SnapshotId={SnapshotId}",
                material.Id,
                snapshot.Id);

            return text;
        }


        var objectId = Guid.NewGuid();

        var storageKey =
            $"link-snapshots/{material.CourseId}/" +
            $"{material.Id}/{objectId:N}.txt";

        // Повторно використовуємо наявний
        // IFileStorageService.UploadAsync(IFormFile, key).
        using var stream = new MemoryStream(
            bytes,
            writable: false);

        IFormFile file = new FormFile(
            stream,
            0,
            bytes.Length,
            "file",
            "snapshot.txt")
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/plain; charset=utf-8"
        };

        await _storage.UploadAsync(
            file,
            storageKey);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Перевіряємо, що матеріал досі
            // існує та його URL не змінився.
            var currentUrl = await _db
                .Set<CourseMaterial>()
                .AsNoTracking()
                .Where(x =>
                    x.Id == material.Id &&
                    x.Type == CourseMaterialType.Link)
                .Select(x => x.Url)
                .SingleOrDefaultAsync(cancellationToken);

            if (!string.Equals(
                    currentUrl,
                    sourceUrl,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Посилання матеріалу змінилося " +
                    "під час створення знімка.");
            }

            var newSnapshot = new CourseMaterialContentSnapshot
            {
                CourseMaterialId = material.Id,
                SourceUrl = sourceUrl,
                StorageKey = storageKey,
                ContentSha256 = newHash,
                CharacterCount = text.Length,
                FetchedAtUtc = DateTime.UtcNow
            };

            _db.Set<CourseMaterialContentSnapshot>()
                .Add(newSnapshot);

            await _db.SaveChangesAsync(
                cancellationToken);

            _logger.LogInformation(
                "LINK SNAPSHOT CREATED: " +
                "MaterialId={MaterialId}, " +
                "SnapshotId={SnapshotId}, " +
                "Characters={Characters}",
                material.Id,
                newSnapshot.Id,
                text.Length);

            return text;
        }
        catch
        {
            // Якщо запис у БД не вдався,
            // видаляємо вже завантажений файл.
            try
            {
                await _storage.DeleteAsync(storageKey);
            }
            catch (Exception cleanupException)
            {
                _logger.LogWarning(
                    cleanupException,
                    "Could not cleanup orphan link snapshot: {Key}",
                    storageKey);
            }

            throw;
        }
    }

    private static string CalculateSha256(byte[] bytes)
    {
        return Convert.ToHexString(
            SHA256.HashData(bytes));
    }
}
