
namespace AiLearningPlatform.Services.Implementations.Helpers;

public static class AiExistingQuestionsValidator
{
    private const int MaxExistingQuestions = 100;
    private const int MaxQuestionLength = 2000;
    private const int MaxTotalCharacters = 15000;

    public static void Validate(
        IReadOnlyList<string>? questions)
    {
        if (questions == null || questions.Count == 0)
            return;

        if (questions.Count > MaxExistingQuestions)
        {
            throw new ArgumentException(
                $"Можна передати не більше " +
                $"{MaxExistingQuestions} наявних питань.");
        }

        if (questions.Any(x =>
            string.IsNullOrWhiteSpace(x) ||
            x.Length > MaxQuestionLength))
        {
            throw new ArgumentException(
                "Наявні питання не можуть бути порожніми " +
                "або довшими за 2000 символів.");
        }

        var totalCharacters = questions.Sum(x => x.Length);

        if (totalCharacters > MaxTotalCharacters)
        {
            throw new ArgumentException(
                "Сумарний обсяг наявних питань " +
                "перевищує 15000 символів.");
        }
    }
}
