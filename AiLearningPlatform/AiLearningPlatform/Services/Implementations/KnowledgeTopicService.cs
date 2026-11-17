using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.KnowledgeGraph;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;

namespace AiLearningPlatform.Services.Implementations;

public sealed class KnowledgeTopicService
    : IKnowledgeTopicService
{
    private readonly IRepository<CourseKnowledgeGraph>
        _graphRepository;

    private readonly IRepository<KnowledgeTopic>
        _topicRepository;

    private readonly IRepository<KnowledgeTopicConcept>
        _topicConceptRepository;

    private readonly IRepository<KnowledgeConcept>
        _conceptRepository;

    private readonly ICourseAccessService _courseAccess;
    private readonly ApplicationDbContext _db;

    public KnowledgeTopicService(
        IRepository<CourseKnowledgeGraph> graphRepository,
        IRepository<KnowledgeTopic> topicRepository,
        IRepository<KnowledgeTopicConcept> topicConceptRepository,
        IRepository<KnowledgeConcept> conceptRepository,
        ICourseAccessService courseAccess,
        ApplicationDbContext db)
    {
        _graphRepository = graphRepository;
        _topicRepository = topicRepository;
        _topicConceptRepository = topicConceptRepository;
        _conceptRepository = conceptRepository;
        _courseAccess = courseAccess;
        _db = db;
    }


    //create
    public async Task<KnowledgeTopicDto> CreateAsync(
        int courseId,
        CreateKnowledgeTopicDto request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            throw new ArgumentException(
                "Дані для створення теми не передані.");
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException(
                "Назва навчальної теми обов'язкова.");
        }

        var name = Regex.Replace(
            request.Name.Trim(),
            @"\s+",
            " ");

        var normalizedName = name.ToUpperInvariant();

        if (name.Length > 200)
        {
            throw new ArgumentException(
                "Назва теми не може перевищувати 200 символів.");
        }

        var description = request.Description?.Trim();

        if (description?.Length > 1500)
        {
            throw new ArgumentException(
                "Опис теми не може перевищувати 1500 символів.");
        }

        if (request.ConceptIds == null ||
            request.ConceptIds.Count == 0)
        {
            throw new ArgumentException(
                "Тема повинна містити хоча б одне поняття.");
        }

        var conceptIds = request.ConceptIds.ToArray();

        if (conceptIds.Any(x => x <= 0) ||
            conceptIds.Distinct().Count() != conceptIds.Length)
        {
            throw new ArgumentException(
                "Перелік понять містить некоректні " +
                "або повторені ID.");
        }
         
        await _courseAccess.GetOwnedAsync(courseId);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
         
        var graph = await _graphRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new
            {
                x.Id,
                x.Revision
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Спочатку потрібно створити граф знань курсу.");
        }
         
        var hasOutdatedTopics = await _topicRepository.Query()
            .AsNoTracking()
            .AnyAsync(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision != graph.Revision,
                cancellationToken);

        if (hasOutdatedTopics)
        {
            throw new InvalidOperationException(
                "Навчальні теми не відповідають " +
                "поточній ревізії графа. " +
                "Спочатку онови тематичну структуру.");
        }
         
        var nameExists = await _topicRepository.Query()
            .AsNoTracking()
            .AnyAsync(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.NormalizedName == normalizedName,
                cancellationToken);

        if (nameExists)
        {
            throw new InvalidOperationException(
                "Тема з такою назвою вже існує " +
                "в цьому графі, зокрема серед архівних тем.");
        }
         
        var activeConceptIds = await _conceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        var validIds = activeConceptIds.ToHashSet();

        if (conceptIds.Any(id => !validIds.Contains(id)))
        {
            throw new ArgumentException(
                "Деякі поняття не належать " +
                "до актуального графа цього курсу.");
        }
         
        var existingTopics = await _topicRepository.Query()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        if (request.Order < 1 ||
            request.Order > existingTopics.Count + 1)
        {
            throw new ArgumentException(
                $"Позиція нової теми повинна бути " +
                $"від 1 до {existingTopics.Count + 1}.");
        }
         
        var topic = new KnowledgeTopic
        {
            CourseKnowledgeGraphId = graph.Id,
            Name = name,
            NormalizedName = normalizedName,
            Description = string.IsNullOrWhiteSpace(description)
                ? null
                : description,
            Order = request.Order,
            IsActive = true,
            LastSeenRevision = graph.Revision,
            IsManuallyEdited = true
        };

        _topicRepository.Create(topic);
         
        foreach (var conceptId in conceptIds)
        {
            _topicConceptRepository.Create(
                new KnowledgeTopicConcept
                {
                    Topic = topic,
                    KnowledgeConceptId = conceptId
                });
        }
         
        existingTopics.Insert(request.Order - 1, topic);

        for (var index = 0; index < existingTopics.Count; index++)
        {
            existingTopics[index].Order = index + 1;
        }
         
        await _topicRepository.SaveAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new KnowledgeTopicDto(
            topic.Id,
            topic.Name,
            topic.Description,
            topic.Order,
            conceptIds.OrderBy(x => x).ToArray(),
            topic.IsManuallyEdited);
    }



    //delete
    public async Task DeleteAsync(
        int courseId,
        int topicId,
        int? transferToTopicId = null,
        CancellationToken cancellationToken = default)
    {
        if (topicId <= 0)
        {
            throw new ArgumentException(
                "Некоректний ID навчальної теми.");
        }

        if (transferToTopicId.HasValue &&
            transferToTopicId.Value <= 0)
        {
            throw new ArgumentException(
                "Некоректний ID теми для перенесення.");
        }

        if (transferToTopicId == topicId)
        {
            throw new ArgumentException(
                "Не можна переносити поняття " +
                "до теми, яку видаляємо.");
        }
         
        await _courseAccess.GetOwnedAsync(courseId);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
         
        var graph = await _graphRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new
            {
                x.Id,
                x.Revision
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Граф знань курсу не знайдено.");
        }
         
        var topics = await _topicRepository.Query()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var topic = topics.FirstOrDefault(x => x.Id == topicId);

        if (topic == null)
        {
            throw new KeyNotFoundException(
                "Актуальну навчальну тему не знайдено.");
        }
         
        if (topics.Count <= 1)
        {
            throw new InvalidOperationException(
                "Не можна видалити останню навчальну тему.");
        }
         
        var hasOutdatedTopics = await _topicRepository.Query()
            .AsNoTracking()
            .AnyAsync(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision != graph.Revision,
                cancellationToken);

        if (hasOutdatedTopics)
        {
            throw new InvalidOperationException(
                "Тематична структура не відповідає " +
                "поточній ревізії графа.");
        }
         
        var activeConceptIds = await _conceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);
         
        var topicIds = topics
            .Select(x => x.Id)
            .ToArray();

        var links = await _topicConceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                topicIds.Contains(x.KnowledgeTopicId) &&
                x.Concept.CourseKnowledgeGraphId == graph.Id &&
                x.Concept.IsActive)
            .Select(x => new
            {
                x.KnowledgeTopicId,
                x.KnowledgeConceptId
            })
            .ToListAsync(cancellationToken);
         
        var coveredBefore = links
            .Select(x => x.KnowledgeConceptId)
            .ToHashSet();

        var alreadyUncovered = activeConceptIds
            .Where(id => !coveredBefore.Contains(id))
            .ToArray();

        if (alreadyUncovered.Length > 0)
        {
            throw new InvalidOperationException(
                "Тематична структура вже має " +
                "поняття без тем. " +
                "Спочатку виправ покриття. " +
                $"ID: {string.Join(", ", alreadyUncovered)}.");
        }
         
        var coveredByOtherTopics = links
            .Where(x => x.KnowledgeTopicId != topicId)
            .Select(x => x.KnowledgeConceptId)
            .ToHashSet();

        var orphanedConceptIds = links
            .Where(x => x.KnowledgeTopicId == topicId)
            .Select(x => x.KnowledgeConceptId)
            .Distinct()
            .Where(id => !coveredByOtherTopics.Contains(id))
            .OrderBy(id => id)
            .ToArray();
         
        KnowledgeTopic? targetTopic = null;

        if (transferToTopicId.HasValue)
        {
            targetTopic = topics.FirstOrDefault(x =>
                x.Id == transferToTopicId.Value);

            if (targetTopic == null)
            {
                throw new KeyNotFoundException(
                    "Тему для перенесення понять " +
                    "не знайдено серед актуальних тем курсу.");
            }
        }
         
        if (orphanedConceptIds.Length > 0 &&
            targetTopic == null)
        {
            throw new InvalidOperationException(
                "Неможливо видалити тему: " +
                "деякі поняття залишаться без " +
                "навчальної теми. " +
                $"ID: {string.Join(", ", orphanedConceptIds)}. " +
                "Вкажи transferToTopicId для їх перенесення.");
        }
         
        if (targetTopic != null &&
            orphanedConceptIds.Length > 0)
        {
            var targetConceptIds = links
                .Where(x => x.KnowledgeTopicId == targetTopic.Id)
                .Select(x => x.KnowledgeConceptId)
                .ToHashSet();

            foreach (var conceptId in orphanedConceptIds)
            {
                if (!targetConceptIds.Add(conceptId))
                    continue;

                _topicConceptRepository.Create(
                    new KnowledgeTopicConcept
                    {
                        KnowledgeTopicId = targetTopic.Id,
                        KnowledgeConceptId = conceptId
                    });
            }
             
            targetTopic.IsManuallyEdited = true;
        }
         
        topic.IsActive = false;
        topic.IsManuallyEdited = true;
         
        var remainingTopics = topics
            .Where(x => x.Id != topicId)
            .ToArray();

        for (var index = 0; index < remainingTopics.Length; index++)
        {
            remainingTopics[index].Order = index + 1;
        }
         
        await _topicRepository.SaveAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }


    //update
    public async Task<KnowledgeTopicDto> UpdateAsync(
        int courseId,
        int topicId,
        UpdateKnowledgeTopicDto request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            throw new ArgumentException(
                "Дані для редагування теми не передані.");
        }

        if (string.IsNullOrWhiteSpace(request.Name) ||
            request.Name.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Назва теми повинна містити від 1 до 200 символів.");
        }

        var description = request.Description?.Trim();

        if (description?.Length > 1500)
        {
            throw new ArgumentException(
                "Опис теми не може перевищувати 1500 символів.");
        }

        if (request.ConceptIds == null ||
            request.ConceptIds.Count == 0 ||
            request.ConceptIds.Any(x => x <= 0))
        {
            throw new ArgumentException(
                "Тема повинна містити хоча б одне поняття.");
        }

        var requestedIds = request.ConceptIds.ToArray();

        if (requestedIds.Distinct().Count() != requestedIds.Length)
        {
            throw new ArgumentException(
                "Перелік понять містить повторені ID.");
        }
         
        await _courseAccess.GetOwnedAsync(courseId);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var graph = await _graphRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new
            {
                x.Id,
                x.Revision
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Граф знань курсу не знайдено.");
        }
         
        var topics = await _topicRepository.Query()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var topic = topics.FirstOrDefault(x => x.Id == topicId);

        if (topic == null)
        {
            throw new KeyNotFoundException(
                "Актуальну навчальну тему не знайдено. " +
                "Можливо, після її створення граф було оновлено.");
        }

        if (request.Order < 1 || request.Order > topics.Count)
        {
            throw new ArgumentException(
                $"Порядок теми повинен бути " +
                $"від 1 до {topics.Count}.");
        }
         
        var name = Regex.Replace(
            request.Name.Trim(), @"\s+", " ");

        var normalizedName = name.ToUpperInvariant();

        var nameExists = await _topicRepository.Query()
            .AsNoTracking()
            .AnyAsync(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.Id != topicId &&
                x.NormalizedName == normalizedName,
                cancellationToken);

        if (nameExists)
        {
            throw new InvalidOperationException(
                "Тема з такою назвою вже існує " +
                "в історії цього графа.");
        }
         
        var activeConceptIds = await _conceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        var activeIdSet = activeConceptIds.ToHashSet();

        if (requestedIds.Any(x => !activeIdSet.Contains(x)))
        {
            throw new ArgumentException(
                "Деякі поняття не належать " +
                "до актуального графа цього курсу.");
        }
         
        var currentTopicIds = topics
            .Select(x => x.Id)
            .ToArray();

        var otherCoveredIds = await _topicConceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                currentTopicIds.Contains(x.KnowledgeTopicId) &&
                x.KnowledgeTopicId != topicId &&
                x.Concept.CourseKnowledgeGraphId == graph.Id &&
                x.Concept.IsActive)
            .Select(x => x.KnowledgeConceptId)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        var coveredAfterUpdate = otherCoveredIds
            .Concat(requestedIds)
            .ToHashSet();

        var uncoveredIds = activeConceptIds
            .Where(x => !coveredAfterUpdate.Contains(x))
            .OrderBy(x => x)
            .ToArray();

        if (uncoveredIds.Length > 0)
        {
            throw new InvalidOperationException(
                "Неможливо зберегти зміни: деякі поняття " +
                "залишаться без навчальної теми. " +
                $"ID: {string.Join(", ", uncoveredIds)}.");
        }
         
        topic.Name = name;
        topic.NormalizedName = normalizedName;
        topic.Description = string.IsNullOrWhiteSpace(description)
            ? null
            : description;
        topic.IsManuallyEdited = true;
         
        var currentLinks = await _topicConceptRepository.Query()
            .Where(x => x.KnowledgeTopicId == topicId)
            .ToListAsync(cancellationToken);

        var requestedSet = requestedIds.ToHashSet();

        foreach (var link in currentLinks)
        {
            if (!requestedSet.Contains(link.KnowledgeConceptId))
            {
                _topicConceptRepository.Delete(link);
            }
        }

        var existingLinkIds = currentLinks
            .Select(x => x.KnowledgeConceptId)
            .ToHashSet();

        foreach (var conceptId in requestedIds)
        {
            if (!existingLinkIds.Contains(conceptId))
            {
                _topicConceptRepository.Create(
                    new KnowledgeTopicConcept
                    {
                        KnowledgeTopicId = topic.Id,
                        KnowledgeConceptId = conceptId
                    });
            }
        }
         
        var orderedTopics = topics
            .Where(x => x.Id != topicId)
            .ToList();

        orderedTopics.Insert(request.Order - 1, topic);

        for (var index = 0; index < orderedTopics.Count; index++)
        {
            orderedTopics[index].Order = index + 1;
        }

        await _topicRepository.SaveAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new KnowledgeTopicDto(
            topic.Id,
            topic.Name,
            topic.Description,
            topic.Order,
            requestedIds,
            topic.IsManuallyEdited);
    }


    // get by id
    public async Task<CourseKnowledgeTopicsDto> GetByCourseIdAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    { 
        await _courseAccess.GetForReadAsync(courseId);
         
        var graph = await _graphRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new
            {
                x.Id,
                x.CourseId,
                x.Revision
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Для цього курсу граф знань ще не створено.");
        }

        var hasGeneratedTopics =
            await _topicRepository.Query()
                .AsNoTracking()
                .AnyAsync(
                    x => x.CourseKnowledgeGraphId == graph.Id,
                    cancellationToken);

        var topicRows = await _topicRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Description,
                x.Order,
                x.IsManuallyEdited
            })
            .ToListAsync(cancellationToken);

        var topicIds = topicRows
            .Select(x => x.Id)
            .ToArray();

        var links = await _topicConceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                topicIds.Contains(x.KnowledgeTopicId) &&
                x.Concept.CourseKnowledgeGraphId == graph.Id &&
                x.Concept.IsActive)
            .Select(x => new
            {
                x.KnowledgeTopicId,
                x.KnowledgeConceptId
            })
            .ToListAsync(cancellationToken);

        var conceptLookup = links
            .ToLookup(x => x.KnowledgeTopicId);

        var topics = topicRows
            .Select(x => new KnowledgeTopicDto(
                x.Id,
                x.Name,
                x.Description,
                x.Order,
                conceptLookup[x.Id]
                    .Select(link => link.KnowledgeConceptId)
                    .Distinct()
                    .OrderBy(id => id)
                    .ToArray(),
                    x.IsManuallyEdited))
            .ToArray();

        var activeConceptCount =
            await _conceptRepository.Query()
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.CourseKnowledgeGraphId == graph.Id &&
                        x.IsActive,
                    cancellationToken);

        var coveredConceptsCount = links
            .Select(x => x.KnowledgeConceptId)
            .Distinct()
            .Count();

        var isCurrent =
            topics.Length > 0 &&
            activeConceptCount > 0 &&
            coveredConceptsCount == activeConceptCount;

        return new CourseKnowledgeTopicsDto(
            graph.Id,
            graph.CourseId,
            graph.Revision,
            hasGeneratedTopics,
            isCurrent,
            topics.Length,
            coveredConceptsCount,
            topics);
    }
}
