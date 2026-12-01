using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Xml;
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Services.Implementations.Helpers
{

    public static class MoodleXmlQuestionParser
    {
        private const int MaxQuestions = 100;

        private static readonly Regex HtmlTags = new(
            @"<\s*/?\s*(?<name>[a-z][a-z0-9]*)\b[^>]*>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly HashSet<string> AllowedHtmlTags =
            new(StringComparer.OrdinalIgnoreCase)
            {
            "p", "div", "br", "span", "b", "strong",
            "i", "em", "u", "sub", "sup", "code"
            };

        private sealed record ParsedAnswer(string Text, decimal Fraction);

        public static QuestionImportPreviewDto Parse(Stream stream)
        {
            XDocument document;

            try
            {
                using var reader = XmlReader.Create(stream,
                    new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit,
                        XmlResolver = null,
                        MaxCharactersInDocument = 6_000_000
                    });

                document = XDocument.Load(
                    reader, LoadOptions.SetLineInfo);
            }
            catch (XmlException ex)
            {
                throw new ArgumentException(
                    "Некоректний Moodle XML. Перевірте структуру файлу.", ex);
            }

            if (document.Root?.Name != "quiz")
            {
                throw new ArgumentException(
                    "Файл не відповідає формату Moodle XML: " +
                    "відсутній кореневий елемент quiz.");
            }

            if (document.Root.Elements().Any(x => x.Name != "question"))
            {
                throw new ArgumentException(
                    "Moodle XML містить неочікувані елементи.");
            }

            var result = new QuestionImportPreviewDto();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var element in document.Root.Elements("question"))
            {
                var type = ((string?)element.Attribute("type"))?
                    .Trim().ToLowerInvariant();

                if (type == "category")
                    continue;

                if (result.Rows.Count >= MaxQuestions)
                {
                    throw new ArgumentException(
                        $"За один раз можна імпортувати " +
                        $"не більше {MaxQuestions} питань.");
                }

                var lineInfo = (IXmlLineInfo)element;

                var row = new QuestionImportRowDto
                {
                    SheetName = "Moodle XML",
                    RowNumber = lineInfo.HasLineInfo()
                        ? lineInfo.LineNumber
                        : result.Rows.Count + 1
                };

                var question = ParseQuestion(
                    element, type, row.Errors, row.Warnings);

                if (question != null && row.Errors.Count == 0)
                {
                    var key = string.Join(" ",
                        question.Text.Split(
                            (char[]?)null,
                            StringSplitOptions.RemoveEmptyEntries));

                    if (!seen.Add(key))
                        row.Errors.Add("Повторюється текст питання у файлі.");
                }

                if (row.Errors.Count == 0)
                    row.Question = question;

                result.Rows.Add(row);
            }

            if (result.Rows.Count == 0)
            {
                throw new ArgumentException(
                    "У Moodle XML не знайдено питань для імпорту.");
            }

            result.TotalRows = result.Rows.Count;
            result.ValidCount = result.Rows.Count(x => x.IsValid);
            result.InvalidCount = result.TotalRows - result.ValidCount;

            return result;
        }

        private static ImportedQuestionDto? ParseQuestion(
            XElement element,
            string? type,
            List<string> errors,
            List<string> warnings)
        {
            if (type is not ("multichoice" or "truefalse"))
            {
                errors.Add(
                    $"Тип Moodle XML «{type ?? "невідомий"}» " +
                    "поки не підтримується.");
                return null;
            }

            if (element.Descendants().Any(x =>
                x.Name.LocalName is "file" or "image" or "image_base64"))
            {
                errors.Add(
                    "Питання містить вбудовані файли або зображення. " +
                    "Їх імпорт поки не підтримується.");
                return null;
            }

            var questionTextNode = element.Element("questiontext");

            var questionText = ReadText(
                questionTextNode, "Текст питання",
                errors, warnings);

            var points = ReadPoints(element, errors);

            var answerElements = element.Elements("answer").ToList();

            var answers = new List<ParsedAnswer>();

            foreach (var answer in answerElements)
            {
                var answerText = ReadText(
                    answer, "Варіант відповіді",
                    errors, warnings,
                    ((string?)questionTextNode?.Attribute("format")) ?? "html");

                var rawFraction = ((string?)answer.Attribute("fraction"))?.Trim();

                if (!decimal.TryParse(
                        rawFraction,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out var fraction) ||
                    fraction < -100 || fraction > 100)
                {
                    errors.Add(
                        "Варіант відповіді має некоректну вагу fraction.");
                    continue;
                }

                answers.Add(new ParsedAnswer(answerText, fraction));
            }

            if (element.Element("generalfeedback") != null ||
                element.Descendants("feedback").Any() ||
                element.Elements().Any(x =>
                    x.Name.LocalName is "correctfeedback"
                        or "partiallycorrectfeedback"
                        or "incorrectfeedback"))
            {
                AddWarning(warnings,
                    "Коментарі та зворотний зв'язок Moodle не переносяться.");
            }

            if (errors.Count > 0)
                return null;

            if (type == "truefalse")
            {
                return ParseTrueFalse(
                    questionText, points, answers, errors);
            }

            return ParseMultipleChoice(
                element, questionText, points,
                answers, errors, warnings);
        }

        private static ImportedQuestionDto? ParseTrueFalse(
            string text,
            int points,
            List<ParsedAnswer> answers,
            List<string> errors)
        {
            if (answers.Count != 2 ||
                answers.Count(x =>
                    x.Text.Equals("true",
                        StringComparison.OrdinalIgnoreCase)) != 1 ||
                answers.Count(x =>
                    x.Text.Equals("false",
                        StringComparison.OrdinalIgnoreCase)) != 1 ||
                answers.Count(x => x.Fraction == 100) != 1 ||
                answers.Count(x => x.Fraction == 0) != 1)
            {
                errors.Add(
                    "TrueFalse повинен містити відповіді true і false " +
                    "з вагами 100 та 0.");
                return null;
            }

            var trueIsCorrect = answers.Single(x =>
                x.Text.Equals("true",
                    StringComparison.OrdinalIgnoreCase)).Fraction == 100;

            var options = new List<ImportedAnswerOptionDto>
        {
            new()
            {
                Text = "Так",
                IsCorrect = trueIsCorrect,
                Order = 1
            },
            new()
            {
                Text = "Ні",
                IsCorrect = !trueIsCorrect,
                Order = 2
            }
        };

            return Validate(
                text, QuestionType.TrueFalse,
                points, options, errors);
        }

        private static ImportedQuestionDto? ParseMultipleChoice(
            XElement element,
            string text,
            int points,
            List<ParsedAnswer> answers,
            List<string> errors,
            List<string> warnings)
        {
            var singleValue = element.Element("single")?
                .Value.Trim().ToLowerInvariant();

            var single = singleValue switch
            {
                "true" or "1" => true,
                "false" or "0" => false,
                _ => (bool?)null
            };

            if (single == null)
            {
                errors.Add(
                    "Не вказано коректне значення single у Moodle XML.");
                return null;
            }

            if (answers.Count is < 2 or > 6)
            {
                errors.Add(
                    "Підтримується від 2 до 6 варіантів відповіді.");
                return null;
            }

            if (answers.Select(x => x.Text)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != answers.Count)
            {
                errors.Add("Варіанти відповіді не повинні повторюватися.");
                return null;
            }

            var positive = answers.Where(x => x.Fraction > 0).ToList();
            var positiveSum = positive.Sum(x => x.Fraction);

            QuestionType questionType;

            if (single.Value)
            {
                if (positive.Count != 1 ||
                    positive[0].Fraction != 100)
                {
                    errors.Add(
                        "SingleChoice повинен мати одну відповідь " +
                        "з вагою 100%.");
                    return null;
                }

                questionType = QuestionType.SingleChoice;
            }
            else
            {
                if (positive.Count < 2 ||
                    Math.Abs(positiveSum - 100m) > 0.1m)
                {
                    errors.Add(
                        "MultipleChoice повинен мати щонайменше " +
                        "дві правильні відповіді із сумарною " +
                        "позитивною вагою близько 100%.");
                    return null;
                }

                questionType = QuestionType.MultipleChoice;

                AddWarning(warnings,
                    "Часткове оцінювання Moodle не переноситься. " +
                    "В Ilearn бал нараховується лише за повністю " +
                    "правильну відповідь.");
            }

            if (answers.Any(x => x.Fraction < 0))
            {
                AddWarning(warnings,
                    "Від'ємні ваги Moodle не переносяться.");
            }

            var options = answers.Select((answer, index) =>
                new ImportedAnswerOptionDto
                {
                    Text = answer.Text,
                    Order = index + 1,
                    IsCorrect = answer.Fraction > 0
                }).ToList();

            return Validate(
                text, questionType, points, options, errors);
        }

        private static int ReadPoints(
            XElement element,
            List<string> errors)
        {
            var raw = element.Element("defaultgrade")?.Value.Trim();

            if (string.IsNullOrWhiteSpace(raw))
                return 1;

            if (!decimal.TryParse(
                    raw,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var value) ||
                value < 1 ||
                value > int.MaxValue ||
                value != decimal.Truncate(value))
            {
                errors.Add(
                    "Ilearn підтримує лише додатні цілі бали. " +
                    $"Значення defaultgrade: {raw}.");
                return 1;
            }

            return (int)value;
        }

        private static string ReadText(
            XElement? container,
            string fieldName,
            List<string> errors,
            List<string> warnings,
            string defaultFormat = "html")
        {
            var textElement = container?.Element("text");

            if (textElement == null)
            {
                errors.Add($"Не знайдено поле: {fieldName}.");
                return "";
            }

            if (textElement.HasElements)
            {
                errors.Add(
                    $"{fieldName}: вкладені XML-елементи не підтримуються.");
                return "";
            }

            var raw = textElement.Value.Trim();
            var format = ((string?)container?.Attribute("format")
                ?? defaultFormat).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(raw))
            {
                errors.Add($"{fieldName} не може бути порожнім.");
                return "";
            }

            if (format is "plain_text" or "moodle_auto_format")
                return raw;

            if (format != "html")
            {
                errors.Add(
                    $"{fieldName}: формат «{format}» не підтримується.");
                return "";
            }

            if (raw.Contains("@@PLUGINFILE@@",
                    StringComparison.OrdinalIgnoreCase))
            {
                errors.Add(
                    $"{fieldName}: посилання на вбудовані файли " +
                    "не підтримуються.");
                return "";
            }

            var matches = HtmlTags.Matches(raw);

            foreach (Match match in matches)
            {
                var tag = match.Groups["name"].Value;

                if (!AllowedHtmlTags.Contains(tag))
                {
                    errors.Add(
                        $"{fieldName}: HTML-тег <{tag}> не підтримується.");
                    return "";
                }
            }

            var normalized = Regex.Replace(
                raw, @"<\s*br\s*/?\s*>", "\n",
                RegexOptions.IgnoreCase);

            normalized = Regex.Replace(
                normalized, @"<\s*/\s*(p|div)\s*>", "\n",
                RegexOptions.IgnoreCase);

            normalized = HtmlTags.Replace(normalized, "");

            if (Regex.IsMatch(
                normalized, @"<\s*/?\s*[a-z][^>]*>",
                RegexOptions.IgnoreCase))
            {
                errors.Add(
                    $"{fieldName}: некоректне HTML-форматування.");
                return "";
            }

            normalized = WebUtility.HtmlDecode(normalized)
                .Replace('\u00A0', ' ')
                .Trim();

            if (matches.Count > 0)
            {
                AddWarning(warnings,
                    "HTML-форматування Moodle перетворено " +
                    "на звичайний текст.");
            }

            return normalized;
        }

        private static ImportedQuestionDto? Validate(
            string text,
            QuestionType type,
            int points,
            List<ImportedAnswerOptionDto> options,
            List<string> errors)
        {
            if (errors.Count > 0)
                return null;

            try
            {
                TestQuestionValidator.Validate(
                    text,
                    type,
                    points,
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
                Points = points,
                AnswerOptions = options,
                IsAiGenerated = false,
                KnowledgeConceptIds = new List<int>()
            };
        }

        private static void AddWarning(
            List<string> warnings,
            string message)
        {
            if (!warnings.Contains(message))
                warnings.Add(message);
        }
    }
}
