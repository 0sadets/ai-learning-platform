using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.KnowledgeGraph;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class KnowledgeGraphSourceStateService
    : IKnowledgeGraphSourceStateService
{
    private readonly ApplicationDbContext _db;
    private readonly ICourseAccessService _courseAccess;

    public KnowledgeGraphSourceStateService(
        ApplicationDbContext db,
        ICourseAccessService courseAccess)
    {
        _db = db;
        _courseAccess = courseAccess;
    }

    public async Task<string> CalculateHashAsync(
        int courseId,
        IReadOnlyCollection<int> materialIds,
        CancellationToken cancellationToken = default)
    {
        var ids = materialIds
            .Distinct()
            .OrderBy(x => x)
            .ToArray();

        if (ids.Length == 0)
        {
            throw new InvalidOperationException(
                "Не вибрано матеріали для графа.");
        }

        var materials = await _db.Set<CourseMaterial>()
            .AsNoTracking()
            .Where(x =>
                x.CourseId == courseId &&
                ids.Contains(x.Id))
            .ToListAsync(cancellationToken);

        if (materials.Count != ids.Length)
        {
            throw new InvalidOperationException(
                "Деякі джерела графа більше не існують.");
        }

        var linkIds = materials
            .Where(x => x.Type == CourseMaterialType.Link)
            .Select(x => x.Id)
            .ToArray();

        var snapshots = await _db
            .Set<CourseMaterialContentSnapshot>()
            .AsNoTracking()
            .Where(x => linkIds.Contains(x.CourseMaterialId))
            .OrderByDescending(x => x.FetchedAtUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        var builder = new StringBuilder();

        foreach (var material in materials.OrderBy(x => x.Id))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string version;

            switch (material.Type)
            {
                case CourseMaterialType.Text:
                    version = HashText(material.TextContent ?? "");
                    break;

                case CourseMaterialType.File:
                    version = material.StorageKey ?? "";
                    break;

                case CourseMaterialType.Link:
                    {
                        var snapshot = snapshots.FirstOrDefault(x =>
                            x.CourseMaterialId == material.Id &&
                            x.SourceUrl == material.Url);

                        if (snapshot == null)
                        {
                            throw new InvalidOperationException(
                                $"Посилання '{material.Title}' ще не має " +
                                "збереженого знімка навчального вмісту.");
                        }

                        version =
                            $"{material.Url}\n{snapshot.ContentSha256}";

                        break;
                    }

                default:
                    throw new InvalidOperationException(
                        "Невідомий тип навчального матеріалу.");
            }

            var entry =
                $"{material.Id}|{(int)material.Type}|{version}";

            builder.Append(entry.Length);
            builder.Append(':');
            builder.Append(entry);
        }

        return HashText(builder.ToString());
    }

    public async Task<KnowledgeGraphSourceStatusDto> GetStatusAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        await _courseAccess.GetForReadAsync(courseId);

        var graph = await _db.Set<CourseKnowledgeGraph>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.CourseId == courseId,
                cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Граф знань курсу не знайдено.");
        }

        var ids = JsonSerializer.Deserialize<int[]>(
            graph.SourceMaterialIdsJson) ?? Array.Empty<int>();

        if (ids.Length == 0 ||
            string.IsNullOrWhiteSpace(graph.SourceContentHash))
        {
            return new KnowledgeGraphSourceStatusDto(
                graph.Id, courseId, false, ids,
                Array.Empty<int>());
        }

        var existingIds = await _db.Set<CourseMaterial>()
            .AsNoTracking()
            .Where(x =>
                x.CourseId == courseId &&
                ids.Contains(x.Id))
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        var missingIds = ids.Except(existingIds).ToArray();

        if (missingIds.Length > 0)
        {
            return new KnowledgeGraphSourceStatusDto(
                graph.Id, courseId, false, ids, missingIds);
        }

        string? currentHash = null;

        try
        {
            currentHash = await CalculateHashAsync(
                courseId, ids, cancellationToken);
        }
        catch (InvalidOperationException)
        {
            // У джерел більше немає повного
            // стану для порівняння.
        }

        return new KnowledgeGraphSourceStatusDto(
            graph.Id,
            courseId,
            string.Equals(
                graph.SourceContentHash,
                currentHash,
                StringComparison.Ordinal),
            ids,
            Array.Empty<int>());
    }

    private static string HashText(string value)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
