using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using System.Globalization;
using System.Text;

namespace AiLearningPlatform.Services.Implementations.Helpers
{
    public static class GiftQuestionParser
    {
        private const int MaxQuestions = 100;

        private sealed record GiftAnswer(
            string Text,
            bool CorrectMarker,
            decimal? Weight);

        public static QuestionImportPreviewDto Parse(string content)
        {
            var result = new QuestionImportPreviewDto();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var lines = content.Replace("\r\n", "\n").Replace('\r', '\n')
                .Split('\n');

            var buffer = new List<string>();
            var firstLine = 1;

            void Flush()
            {
                if (buffer.Count == 0)
                    return;

                if (result.Rows.Count >= MaxQuestions)
                    throw new ArgumentException(
                        $"За один раз можна імпортувати не більше {MaxQuestions} питань.");

                var errors = new List<string>();
                var question = ParseQuestion(
                    string.Join("\n", buffer), errors);

                if (question != null)
                {
                    var key = string.Join(" ", question.Text.Split(
                        (char[]?)null,
                        StringSplitOptions.RemoveEmptyEntries));

                    if (!seen.Add(key))
                        errors.Add("Повторюється текст питання у файлі.");
                }

                result.Rows.Add(new QuestionImportRowDto
                {
                    SheetName = "GIFT",
                    RowNumber = firstLine,
                    Errors = errors,
                    Question = errors.Count == 0 ? question : null
                });

                buffer.Clear();
            }

            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();

                if (line.Length == 0)
                {
                    Flush();
                    continue;
                }

                if (line.StartsWith("//"))
                    continue;

                if (line.StartsWith("$CATEGORY:", StringComparison.OrdinalIgnoreCase))
                {
                    Flush();
                    continue;
                }

                if (buffer.Count == 0)
                    firstLine = i + 1;

                buffer.Add(line);
            }

            Flush();

            if (result.Rows.Count == 0)
                throw new ArgumentException("У GIFT-файлі не знайдено питань.");

            result.TotalRows = result.Rows.Count;
            result.ValidCount = result.Rows.Count(x => x.IsValid);
            result.InvalidCount = result.TotalRows - result.ValidCount;

            return result;
        }

        private static ImportedQuestionDto? ParseQuestion(
            string block,
            List<string> errors)
        {
            var open = FindUnescaped(block, '{');

            var close = open < 0
                ? -1
                : FindUnescaped(block, '}', open + 1);

            var nested = open < 0
                ? -1
                : FindUnescaped(block, '{', open + 1);

            if (open < 0 ||
                close < 0 ||
                (nested >= 0 && nested < close) ||
                block[(close + 1)..].Trim().Length > 0)
            {
                errors.Add(
                    "Некоректна структура GIFT або непідтримуваний формат питання.");

                return null;
            }

            var stem = block[..open].Trim();

            if (stem.StartsWith("::"))
            {
                var titleEnd = stem.IndexOf("::", 2, StringComparison.Ordinal);

                if (titleEnd < 0)
                {
                    errors.Add("Некоректна назва питання GIFT.");
                    return null;
                }

                stem = stem[(titleEnd + 2)..].Trim();
            }

            if (stem.StartsWith("[plain]", StringComparison.OrdinalIgnoreCase))
                stem = stem[7..].Trim();
            else if (stem.StartsWith("[", StringComparison.Ordinal))
            {
                errors.Add("Форматовані питання GIFT поки не підтримуються.");
                return null;
            }

            stem = Unescape(stem);

            if (string.IsNullOrWhiteSpace(stem))
            {
                errors.Add("Не вказано текст питання.");
                return null;
            }

            var answerBlock = block[(open + 1)..close].Trim();

            if (answerBlock.Length == 0 || answerBlock.StartsWith("#"))
            {
                errors.Add("Питання без варіантів відповіді не підтримуються.");
                return null;
            }

            var trueFalsePart = answerBlock.Split('#')[0].Trim();

            if (trueFalsePart.Equals("T", StringComparison.OrdinalIgnoreCase) ||
                trueFalsePart.Equals("TRUE", StringComparison.OrdinalIgnoreCase) ||
                trueFalsePart.Equals("F", StringComparison.OrdinalIgnoreCase) ||
                trueFalsePart.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
            {
                var correct = trueFalsePart.StartsWith("T",
                    StringComparison.OrdinalIgnoreCase);

                return Validate(stem, QuestionType.TrueFalse,
                    new List<ImportedAnswerOptionDto>
                    {
                    new() { Text = "Так", IsCorrect = correct, Order = 1 },
                    new() { Text = "Ні", IsCorrect = !correct, Order = 2 }
                    }, errors);
            }

            if (answerBlock.StartsWith("{") || answerBlock.StartsWith("->"))
            {
                errors.Add("Непідтримуваний тип GIFT-питання.");
                return null;
            }

            var answers = ReadAnswers(answerBlock, errors);

            if (errors.Count > 0)
                return null;

            if (answers.Count < 2)
            {
                errors.Add(
                    "Підтримуються лише питання з двома або більше варіантами відповіді.");
                return null;
            }

            if (answers.Count > 6)
            {
                errors.Add("Підтримується максимум шість варіантів відповіді.");
                return null;
            }

            if (answers.Any(x => x.Text.Contains("->")))
            {
                errors.Add("Питання на встановлення відповідностей не підтримуються.");
                return null;
            }

            var weights = answers.Select(x =>
                x.Weight ?? (x.CorrectMarker ? 100m : 0m)).ToArray();

            var positiveCount = weights.Count(x => x > 0);
            var positiveSum = weights.Where(x => x > 0).Sum();

            QuestionType type;

            if (positiveCount == 1 &&
                Math.Abs(positiveSum - 100m) <= 0.01m)
            {
                type = QuestionType.SingleChoice;
            }
            else if (positiveCount >= 2 &&
                     Math.Abs(positiveSum - 100m) <= 0.01m &&
                     answers.All(x => !x.CorrectMarker))
            {
                type = QuestionType.MultipleChoice;
            }
            else
            {
                errors.Add(
                    "Непідтримувана схема оцінювання GIFT. " +
                    "Потрібна одна відповідь із вагою 100% або " +
                    "кілька відповідей із сумарною позитивною вагою 100%.");
                return null;
            }

            var options = answers.Select((answer, index) =>
                new ImportedAnswerOptionDto
                {
                    Text = answer.Text,
                    Order = index + 1,
                    IsCorrect = weights[index] > 0
                }).ToList();

            return Validate(stem, type, options, errors);
        }

        private static List<GiftAnswer> ReadAnswers(
            string block,
            List<string> errors)
        {
            var result = new List<GiftAnswer>();
            var index = 0;

            while (index < block.Length)
            {
                while (index < block.Length && char.IsWhiteSpace(block[index]))
                    index++;

                if (index == block.Length)
                    break;

                if (block[index] != '=' && block[index] != '~')
                {
                    errors.Add("Очікується маркер відповіді = або ~.");
                    return result;
                }

                var isEqual = block[index++] == '=';
                decimal? weight = null;

                if (index < block.Length && block[index] == '%')
                {
                    var end = block.IndexOf('%', index + 1);

                    if (end < 0 ||
                        !decimal.TryParse(
                            block[(index + 1)..end].Replace(',', '.'),
                            NumberStyles.Number,
                            CultureInfo.InvariantCulture,
                            out var parsedWeight) ||
                        parsedWeight < -100 || parsedWeight > 100)
                    {
                        errors.Add("Некоректна відсоткова вага відповіді.");
                        return result;
                    }

                    weight = parsedWeight;
                    index = end + 1;
                }

                var text = new StringBuilder();

                while (index < block.Length)
                {
                    var ch = block[index];

                    if (ch == '\\' && index + 1 < block.Length)
                    {
                        var next = block[index + 1];

                        text.Append(next == 'n' ? '\n' : next);

                        index += 2;
                        continue;
                    }

                    if (ch is '=' or '~')
                        break;

                    if (ch == '#')
                    {
                        index++;

                        while (index < block.Length)
                        {
                            if (block[index] == '\\' && index + 1 < block.Length)
                            {
                                index += 2;
                                continue;
                            }

                            if (block[index] is '=' or '~')
                                break;

                            index++;
                        }

                        break;
                    }

                    text.Append(ch);
                    index++;
                }

                var answerText = text.ToString().Trim();

                if (answerText.Length == 0)
                {
                    errors.Add("Порожній варіант відповіді.");
                    return result;
                }

                result.Add(new GiftAnswer(answerText, isEqual, weight));
            }

            return result;
        }

        private static ImportedQuestionDto? Validate(
            string text,
            QuestionType type,
            List<ImportedAnswerOptionDto> options,
            List<string> errors)
        {
            try
            {
                TestQuestionValidator.Validate(
                    text, type, 1,
                    options.Select(x => new AnswerOption
                    {
                        Text = x.Text,
                        IsCorrect = x.IsCorrect,
                        Order = x.Order
                    }).ToList());
            }
            catch (InvalidOperationException ex)
            {
                errors.Add(ex.Message);
                return null;
            }

            return new ImportedQuestionDto
            {
                Text = text,
                Type = type,
                Points = 1,
                AnswerOptions = options
            };
        }

        private static int FindUnescaped(string text, char target, int start = 0)
        {
            for (var i = start; i < text.Length; i++)
            {
                if (text[i] == '\\')
                {
                    i++;
                    continue;
                }

                if (text[i] == target)
                    return i;
            }

            return -1;
        }

        private static string Unescape(string text)
        {
            var result = new StringBuilder();

            for (var i = 0; i < text.Length; i++)
            {
                if (text[i] == '\\' && i + 1 < text.Length)
                {
                    var next = text[++i];

                    result.Append(next == 'n' ? '\n' : next);
                }
                else
                {
                    result.Append(text[i]);
                }
            }

            return result.ToString();
        }
    }
}
