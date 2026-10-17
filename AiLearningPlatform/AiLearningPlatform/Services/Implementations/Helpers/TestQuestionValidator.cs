using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Services.Implementations.Helpers
{
    public static class TestQuestionValidator
    {
        public static void Validate(
            string text,
            QuestionType type,
            int points,
            IReadOnlyList<AnswerOption> options)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidOperationException(
                    "Текст питання є обов'язковим");

            if (text.Trim().Length > 2000)
                throw new InvalidOperationException(
                    "Текст питання не може перевищувати 2000 символів");

            if (points <= 0)
                throw new InvalidOperationException(
                    "Кількість балів повинна бути більшою за нуль");

            if (options.Count < 2)
                throw new InvalidOperationException(
                    "Питання повинно мати щонайменше два варіанти");

            if (options.Any(x =>
                string.IsNullOrWhiteSpace(x.Text) ||
                x.Text.Trim().Length > 1000))
            {
                throw new InvalidOperationException(
                    "Кожен варіант повинен містити текст " +
                    "довжиною не більше 1000 символів");
            }

            var correctCount = options.Count(x => x.IsCorrect);

            switch (type)
            {
                case QuestionType.SingleChoice:
                    if (correctCount != 1)
                        throw new InvalidOperationException(
                            "SingleChoice повинен мати " +
                            "рівно одну правильну відповідь");
                    break;

                case QuestionType.MultipleChoice:
                    if (correctCount < 2)
                        throw new InvalidOperationException(
                            "MultipleChoice повинен мати " +
                            "щонайменше дві правильні відповіді");
                    break;

                case QuestionType.TrueFalse:
                    if (options.Count != 2 || correctCount != 1)
                        throw new InvalidOperationException(
                            "TrueFalse повинен мати два варіанти " +
                            "та рівно одну правильну відповідь");
                    break;

                case QuestionType.Text:
                    throw new InvalidOperationException(
                        "Текстові питання поки не підтримуються");

                default:
                    throw new InvalidOperationException(
                        "Невідомий тип питання");
            }
        }
    }
}