
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using AiLearningPlatform.Services.Implementations.Helpers;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace AiLearningPlatform.Services.Implementations;

public sealed class TestQuestionExportService : ITestQuestionExportService
{
    private readonly IRepository<Test> _testRepository;

    public TestQuestionExportService(
        IRepository<Test> testRepository)
    {
        _testRepository = testRepository;
    }

    public async Task<QuestionExportFileDto> ExportAsync(
        int testId,
        int currentUserId,
        string format,
        CancellationToken cancellationToken = default)
    {
        var test = await _testRepository.Query()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Course)
            .Include(x => x.Questions)
                .ThenInclude(q => q.AnswerOptions)
            .FirstOrDefaultAsync(
                x => x.Id == testId,
                cancellationToken);

        if (test == null)
            throw new KeyNotFoundException("Тест не знайдено.");

        if (test.Course.CreatedByUserId != currentUserId)
            throw new ForbiddenException(
                "Лише власник курсу може експортувати питання.");

        var questions = test.Questions
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Id)
            .ToList();

        if (questions.Count == 0)
            throw new InvalidOperationException(
                "Тест не містить питань для експорту.");

        foreach (var question in questions)
        {
            if (question.Type == QuestionType.Text)
            {
                throw new InvalidOperationException(
                    "Експорт текстових питань поки не підтримується.");
            }

            TestQuestionValidator.Validate(
                question.Text,
                question.Type,
                question.Points,
                question.AnswerOptions.ToList());
        }

        return format.Trim().ToLowerInvariant() switch
        {
            "xml" => new QuestionExportFileDto(
                BuildMoodleXml(questions),
                "application/xml",
                $"ilearn-test-{testId}-questions.xml"),

            "xlsx" => new QuestionExportFileDto(
                BuildExcel(questions),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"ilearn-test-{testId}-questions.xlsx"),

            "gift" or "txt" => new QuestionExportFileDto(
                BuildGift(questions),
                "text/plain; charset=utf-8",
                $"ilearn-test-{testId}-questions.txt"),

            _ => throw new ArgumentException(
                "Підтримуються формати експорту: xml, xlsx та gift.")
        };
    }


    private static byte[] BuildExcel(
        IReadOnlyList<Question> questions)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Питання");

        var headers = new[]
        {
            "Тип",
            "Питання",
            "Бали",
            "Варіант 1",
            "Варіант 2",
            "Варіант 3",
            "Варіант 4",
            "Варіант 5",
            "Варіант 6",
            "Правильні"
        };

        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i];
            var row = i + 2;

            sheet.Cell(row, 1).Value = question.Type.ToString();
            sheet.Cell(row, 2).Value = question.Text;
            sheet.Cell(row, 3).Value = question.Points;

            if (question.Type == QuestionType.TrueFalse)
            {
                sheet.Cell(row, 10).Value =
                    GetTrueFalseAnswer(question) ? "Так" : "Ні";

                continue;
            }

            var options = question.AnswerOptions
                .OrderBy(x => x.Order)
                .ToList();

            if (options.Count > 6)
            {
                throw new InvalidOperationException(
                    $"Питання №{i + 1} містить більше шести " +
                    "варіантів відповіді.");
            }

            for (var j = 0; j < options.Count; j++)
                sheet.Cell(row, j + 4).Value = options[j].Text;

            var correctNumbers = options
                .Select((option, index) => new
                {
                    option.IsCorrect,
                    Number = index + 1
                })
                .Where(x => x.IsCorrect)
                .Select(x => x.Number.ToString(
                    CultureInfo.InvariantCulture));

            sheet.Cell(row, 10).Value =
                string.Join(";", correctNumbers);
        }

        var headerRange = sheet.Range(1, 1, 1, 10);

        headerRange.Style.Fill.BackgroundColor =
            XLColor.FromHtml("#1F3A5F");

        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Font.Bold = true;

        sheet.Column(1).Width = 20;
        sheet.Column(2).Width = 65;
        sheet.Column(3).Width = 12;

        for (var i = 4; i <= 9; i++)
            sheet.Column(i).Width = 30;

        sheet.Column(10).Width = 20;

        sheet.Range(1, 1, questions.Count + 1, 10)
            .Style.Alignment.WrapText = true;

        sheet.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private static bool GetTrueFalseAnswer(Question question)
    {
        var trueOption = question.AnswerOptions
            .FirstOrDefault(x =>
                x.Text.Trim().Equals(
                    "Так", StringComparison.OrdinalIgnoreCase) ||
                x.Text.Trim().Equals(
                    "True", StringComparison.OrdinalIgnoreCase));

        var falseOption = question.AnswerOptions
            .FirstOrDefault(x =>
                x.Text.Trim().Equals(
                    "Ні", StringComparison.OrdinalIgnoreCase) ||
                x.Text.Trim().Equals(
                    "False", StringComparison.OrdinalIgnoreCase));

        if (trueOption == null ||
            falseOption == null ||
            trueOption.IsCorrect == falseOption.IsCorrect)
        {
            throw new InvalidOperationException(
                $"Питання №{question.Order} містить " +
                "некоректні відповіді TrueFalse.");
        }

        return trueOption.IsCorrect;
    }

    private static byte[] BuildGift(
        IReadOnlyList<Question> questions)
    {
        var builder = new StringBuilder();

        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i];

            builder.Append("::Ilearn question ")
                .Append(i + 1)
                .Append("::[plain] ")
                .Append(EscapeGift(question.Text))
                .AppendLine(" {");

            if (question.Type == QuestionType.TrueFalse)
            {
                builder.AppendLine(
                    GetTrueFalseAnswer(question) ? "T" : "F");
            }
            else
            {
                var options = question.AnswerOptions
                    .OrderBy(x => x.Order)
                    .ToList();

                if (question.Type == QuestionType.SingleChoice)
                {
                    foreach (var option in options)
                    {
                        builder.Append(option.IsCorrect ? "=" : "~")
                            .AppendLine(EscapeGift(option.Text));
                    }
                }
                else if (question.Type == QuestionType.MultipleChoice)
                {
                    var correctCount =
                        options.Count(x => x.IsCorrect);

                    var incorrectCount =
                        options.Count(x => !x.IsCorrect);

                    if (correctCount < 2)
                    {
                        throw new InvalidOperationException(
                            $"Питання №{question.Order} має " +
                            "некоректні правильні відповіді.");
                    }

                    var positiveWeight = Math.Round(
                        100m / correctCount,
                        5,
                        MidpointRounding.AwayFromZero);

                    var negativeWeight = incorrectCount == 0
                        ? 0m
                        : Math.Round(
                            -100m / incorrectCount,
                            5,
                            MidpointRounding.AwayFromZero);

                    foreach (var option in options)
                    {
                        var weight = option.IsCorrect
                            ? positiveWeight
                            : negativeWeight;

                        builder.Append("~%")
                            .Append(weight.ToString(
                                "0.#####",
                                CultureInfo.InvariantCulture))
                            .Append('%')
                            .AppendLine(EscapeGift(option.Text));
                    }
                }
                else
                {
                    throw new InvalidOperationException(
                        "Непідтримуваний тип питання.");
                }
            }

            builder.AppendLine("}");
            builder.AppendLine();
        }

        return new UTF8Encoding(false).GetBytes(
            builder.ToString());
    }

    private static string EscapeGift(string value)
    {
        var normalized = value
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');

        var result = new StringBuilder();

        foreach (var ch in normalized)
        {
            switch (ch)
            {
                case '\\':
                    result.Append(@"\\");
                    break;
                case '~':
                    result.Append(@"\~");
                    break;
                case '=':
                    result.Append(@"\=");
                    break;
                case '#':
                    result.Append(@"\#");
                    break;
                case '{':
                    result.Append(@"\{");
                    break;
                case '}':
                    result.Append(@"\}");
                    break;
                case ':':
                    result.Append(@"\:");
                    break;
                case '\n':
                    result.Append(@"\n");
                    break;
                default:
                    result.Append(ch);
                    break;
            }
        }

        return result.ToString();
    }


    private static byte[] BuildMoodleXml(
        IReadOnlyList<Question> questions)
    {
        var quiz = new XElement("quiz");

        foreach (var question in questions)
        {
            var type = question.Type == QuestionType.TrueFalse
                ? "truefalse"
                : "multichoice";

            var element = new XElement("question",
                new XAttribute("type", type),
                new XElement("name",
                    new XElement("text",
                        $"Ilearn question {question.Order}")),
                new XElement("questiontext",
                    new XAttribute("format", "plain_text"),
                    new XElement("text", question.Text)),
                new XElement("defaultgrade",
                    question.Points.ToString(
                        CultureInfo.InvariantCulture)));

            if (question.Type == QuestionType.TrueFalse)
            {
                AppendTrueFalseAnswers(element, question);
            }
            else
            {
                AppendChoiceAnswers(element, question);
            }

            quiz.Add(element);
        }

        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            quiz);

        using var stream = new MemoryStream();

        using (var writer = XmlWriter.Create(
            stream,
            new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true,
                IndentChars = "  "
            }))
        {
            document.Save(writer);
        }

        return stream.ToArray();
    }

    private static void AppendChoiceAnswers(
        XElement element,
        Question question)
    {
        var options = question.AnswerOptions
            .OrderBy(x => x.Order)
            .ToList();

        var isSingle =
            question.Type == QuestionType.SingleChoice;

        element.Add(
            new XElement("single",
                isSingle ? "true" : "false"),
            new XElement("shuffleanswers", "0"),
            new XElement("answernumbering", "abc"));

        var correctCount = options.Count(x => x.IsCorrect);

        if (correctCount == 0)
            throw new InvalidOperationException(
                "Питання не містить правильних відповідей.");

        var correctFraction = isSingle
            ? 100m
            : Math.Round(
                100m / correctCount,
                5,
                MidpointRounding.AwayFromZero);

        foreach (var option in options)
        {
            var fraction = option.IsCorrect
                ? correctFraction
                : 0m;

            element.Add(new XElement("answer",
                new XAttribute("fraction",
                    fraction.ToString(
                        CultureInfo.InvariantCulture)),
                new XAttribute("format", "plain_text"),
                new XElement("text", option.Text)));
        }
    }

    private static void AppendTrueFalseAnswers(
        XElement element,
        Question question)
    {
        var options = question.AnswerOptions.ToList();

        var trueOption = options.FirstOrDefault(x =>
            x.Text.Trim().Equals(
                "Так", StringComparison.OrdinalIgnoreCase) ||
            x.Text.Trim().Equals(
                "True", StringComparison.OrdinalIgnoreCase));

        var falseOption = options.FirstOrDefault(x =>
            x.Text.Trim().Equals(
                "Ні", StringComparison.OrdinalIgnoreCase) ||
            x.Text.Trim().Equals(
                "False", StringComparison.OrdinalIgnoreCase));

        if (trueOption == null || falseOption == null)
        {
            throw new InvalidOperationException(
                "Некоректні варіанти відповіді TrueFalse.");
        }

        element.Add(
            new XElement("answer",
                new XAttribute("fraction",
                    trueOption.IsCorrect ? "100" : "0"),
                new XElement("text", "true")),

            new XElement("answer",
                new XAttribute("fraction",
                    falseOption.IsCorrect ? "100" : "0"),
                new XElement("text", "false")));
    }
}
