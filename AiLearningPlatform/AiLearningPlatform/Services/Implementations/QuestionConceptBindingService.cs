using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class QuestionConceptBindingService
{
    private readonly IRepository<KnowledgeConcept> _conceptRepository;
    private readonly IRepository<QuestionKnowledgeConcept> _linkRepository;

    public QuestionConceptBindingService(
        IRepository<KnowledgeConcept> conceptRepository,
        IRepository<QuestionKnowledgeConcept> linkRepository)
    {
        _conceptRepository = conceptRepository;
        _linkRepository = linkRepository;
    }

    public async Task ValidateForCourseAsync(
        int courseId,
        IReadOnlyCollection<int>? conceptIds,
        CancellationToken cancellationToken = default)
    {
        if (conceptIds == null || conceptIds.Count == 0)
            return;

        var ids = conceptIds.ToArray();

        if (ids.Any(id => id <= 0))
        {
            throw new InvalidOperationException(
                "ID навчального поняття повинен бути додатним.");
        }

        if (ids.Distinct().Count() != ids.Length)
        {
            throw new InvalidOperationException(
                "Перелік навчальних понять містить повторені ID.");
        }

        var validCount = await _conceptRepository
            .Query()
            .AsNoTracking()
            .CountAsync(
                x => x.IsActive &&
                     x.Graph.CourseId == courseId &&
                     ids.Contains(x.Id),
                cancellationToken);

        if (validCount != ids.Length)
        {
            throw new InvalidOperationException(
                "Одне або декілька понять не належать " +
                "активному графу цього курсу.");
        }
    }

    public async Task ValidateQuestionsAsync(
        int courseId,
        IReadOnlyCollection<CreateQuestionDto> questions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(questions);

        var allIds = new HashSet<int>();
        var questionNumber = 0;

        foreach (var question in questions)
        {
            questionNumber++;

            if (question == null)
            {
                throw new InvalidOperationException(
                    $"Питання №{questionNumber} не може бути порожнім.");
            }

            var ids = question.KnowledgeConceptIds
                ?? new List<int>();

            if (ids.Any(id => id <= 0))
            {
                throw new InvalidOperationException(
                    $"Питання №{questionNumber}: " +
                    "ID поняття повинен бути додатним.");
            }

            if (ids.Distinct().Count() != ids.Count)
            {
                throw new InvalidOperationException(
                    $"Питання №{questionNumber}: " +
                    "поняття не повинні повторюватися.");
            }

            foreach (var id in ids)
            {
                allIds.Add(id);
            }
        }

        await ValidateForCourseAsync(
            courseId,
            allIds,
            cancellationToken);
    }

    public void ReplaceWithManualLinks(
        Question question,
        IReadOnlyCollection<int> conceptIds)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(conceptIds);

        var requestedIds = conceptIds.ToHashSet();

        var existingLinks = question.KnowledgeConceptLinks
            .ToList();

        foreach (var link in existingLinks)
        {
            if (!requestedIds.Contains(link.KnowledgeConceptId))
            {
                _linkRepository.Delete(link);

                question.KnowledgeConceptLinks.Remove(link);
                continue;
            }

            link.Source = QuestionConceptLinkSource.Manual;
            link.IsConfirmed = true;
        }

        var existingIds = question.KnowledgeConceptLinks
            .Select(x => x.KnowledgeConceptId)
            .ToHashSet();

        foreach (var conceptId in requestedIds)
        {
            if (existingIds.Contains(conceptId))
                continue;

            question.KnowledgeConceptLinks.Add(
                new QuestionKnowledgeConcept
                {
                    KnowledgeConceptId = conceptId,
                    Source = QuestionConceptLinkSource.Manual,
                    IsConfirmed = true,
                    CreatedAtUtc = DateTime.UtcNow
                });
        }
    }
}