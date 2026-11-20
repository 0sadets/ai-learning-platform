using AiLearningPlatform.Models.Domain.Entities;

namespace AiLearningPlatform.Services.Implementations.Analytics;

public static class ConceptMasteryCalculator
{
    public static ConceptMasteryCalculation Calculate(
        IEnumerable<TestAttemptConceptAssessment> source)
    {
        var observations = source.ToArray();

        var questionsCount = observations
            .Select(x => x.QuestionId)
            .Distinct()
            .Count();

        if (questionsCount == 0)
        {
            return new ConceptMasteryCalculation(
                null, 0, 0, 0, "NoData");
        }

        var totalWeight = observations.Sum(x =>
            (decimal)x.QuestionPoints /
            Math.Max(1, x.LinkedConceptsCount));

        var correctWeight = observations
            .Where(x => x.IsCorrect)
            .Sum(x =>
                (decimal)x.QuestionPoints /
                Math.Max(1, x.LinkedConceptsCount));

        decimal? percentage = totalWeight > 0m
            ? Math.Round(
                correctWeight * 100m / totalWeight,
                1,
                MidpointRounding.AwayFromZero)
            : null;

        var status = questionsCount < 3
            ? "Limited"
            : "Sufficient";

        return new ConceptMasteryCalculation(
            percentage,
            questionsCount,
            observations.Count(x => x.IsAnswered),
            observations.Count(x => x.IsCorrect),
            percentage.HasValue ? status : "NoData");
    }
}

public sealed record ConceptMasteryCalculation(
    decimal? Percent,
    int QuestionsCount,
    int AnsweredCount,
    int CorrectCount,
    string DataStatus);