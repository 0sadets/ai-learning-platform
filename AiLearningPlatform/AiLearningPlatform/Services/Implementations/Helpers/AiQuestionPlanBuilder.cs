
using AiLearningPlatform.Models.DTOs.Ai;

namespace AiLearningPlatform.Services.Implementations.Helpers;

public static class AiQuestionPlanBuilder
{
    public static List<AiQuestionGenerationPlan> Build(
        AiQuestionCountsDto counts)
    {
        ArgumentNullException.ThrowIfNull(counts);

        if (counts.SingleChoice < 0 ||
            counts.MultipleChoice < 0 ||
            counts.TrueFalse < 0)
        {
            throw new ArgumentException(
                "Кількість запитань не може бути від'ємною.");
        }

        var remaining = new Dictionary<int, int>
        {
            [1] = counts.SingleChoice,
            [2] = counts.MultipleChoice,
            [3] = counts.TrueFalse
        };

        var total = (long)counts.SingleChoice
            + counts.MultipleChoice
            + counts.TrueFalse;

        if (total <= 0 || total > int.MaxValue)
        {
            throw new ArgumentException(
                "Некоректна загальна кількість запитань.");
        }

        var plans = new List<AiQuestionGenerationPlan>(
            (int)total);

        var trueFalseIndex = 0;

        // Чергуємо типи, поки не виконаємо
        // точну кількість кожного.
        while (plans.Count < total)
        {
            foreach (var type in new[] { 1, 2, 3 })
            {
                if (remaining[type] <= 0)
                    continue;

                bool? expectedTruth = null;

                if (type == 3)
                {
                    expectedTruth =
                        trueFalseIndex % 2 == 0;

                    trueFalseIndex++;
                }

                plans.Add(new AiQuestionGenerationPlan(
                    type,
                    expectedTruth));

                remaining[type]--;
            }
        }

        return plans;
    }
}
