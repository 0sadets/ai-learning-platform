using System.Globalization;
using System.Text;
using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using AiLearningPlatform.Services.Implementations.Helpers;
using AiLearningPlatform.Services.Interfaces;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class TestQuestionImportService : ITestQuestionImportService
{
    private const long MaxFileBytes = 5 * 1024 * 1024;
    private const int MaxQuestions = 100;

    private static readonly string[] Headers =
    {
        "Тип", "Питання", "Бали", "Варіант 1", "Варіант 2",
        "Варіант 3", "Варіант 4", "Варіант 5", "Варіант 6", "Правильні"
    };

    private readonly IRepository<Course> _courseRepository;

    public TestQuestionImportService(IRepository<Course> courseRepository)
    {
        _courseRepository = courseRepository;
    }

    public async Task<QuestionImportPreviewDto> PreviewAsync(
        int courseId,
        int userId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        var course = await _courseRepository.Query()
            .AsNoTracking()
            .Where(x => x.Id == courseId && !x.IsArchived)
            .Select(x => new { x.CreatedByUserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (course == null)
            throw new KeyNotFoundException("Курс не знайдено.");

        if (course.CreatedByUserId != userId)
            throw new ForbiddenException("Імпортувати питання може лише власник курсу.");

        if (file == null || file.Length == 0 || file.Length > MaxFileBytes)
            throw new ArgumentException("Файл має бути непорожнім і не перевищувати 5 МБ.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (extension is not (".xlsx" or ".txt" or ".gift" or ".xml"))
        {
            throw new ArgumentException(
                "Підтримуються формати XLSX, Moodle GIFT та Moodle XML.");
        }

        await using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);
        stream.Position = 0;

        if (extension == ".xml")
        {
            return MoodleXmlQuestionParser.Parse(stream);
        }

        if (extension is ".txt" or ".gift")
        {
            try
            {
                using var reader = new StreamReader(
                    stream,
                    new UTF8Encoding(false, true),
                    detectEncodingFromByteOrderMarks: true,
                    bufferSize: 1024,
                    leaveOpen: true);

                var content = await reader.ReadToEndAsync(cancellationToken);

                return GiftQuestionParser.Parse(content);
            }
            catch (DecoderFallbackException ex)
            {
                throw new ArgumentException(
                    "Не вдалося прочитати текстовий файл. " +
                    "Для GIFT використовуйте кодування UTF-8.", ex);
            }
        }

        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            throw new ArgumentException("Не вдалося прочитати XLSX-файл. Перевірте його формат.", ex);
        }

        using (workbook)
            return Parse(workbook);
    }

    private static QuestionImportPreviewDto Parse(XLWorkbook workbook)
    {
        var result = new QuestionImportPreviewDto();

        var seen = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var matchedSheets = 0;

        foreach (var sheet in workbook.Worksheets)
        {
            var header = FindHeader(sheet);

            if (header == null)
            {
                result.SkippedSheets.Add(sheet.Name);
                continue;
            }

            matchedSheets++;

            var (headerRow, columns) = header.Value;

            var lastRow = sheet.LastRowUsed()?.RowNumber()
                ?? headerRow;

            if (lastRow - headerRow > 3000)
            {
                throw new ArgumentException(
                    $"Аркуш «{sheet.Name}» містить надто великий " +
                    "діапазон рядків для імпорту.");
            }

            for (var rowNumber = headerRow + 1;
                 rowNumber <= lastRow;
                 rowNumber++)
            {
                var hasFormula = columns
                  .Where(column => column > 0)
                  .Any(column => sheet.Cell(rowNumber, column).HasFormula);

                var values = columns
                    .Select(column =>
                    {
                        if (column == 0)
                            return "";

                        var cell = sheet.Cell(rowNumber, column);

                        return cell.HasFormula
                            ? ""
                            : cell.GetString().Trim();
                    })
                    .ToArray();

                if (!hasFormula &&
                    values.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                if (result.Rows.Count >= MaxQuestions)
                {
                    throw new ArgumentException(
                        $"За один раз можна імпортувати " +
                        $"не більше {MaxQuestions} питань.");
                }

                var row = new QuestionImportRowDto
                {
                    SheetName = sheet.Name,
                    RowNumber = rowNumber
                };

                if (hasFormula)
                {
                    row.Errors.Add(
                        "Формули в питаннях не підтримуються.");
                }
                else
                {
                    var question = ParseQuestion(
                        values,
                        row.Errors);

                    if (question != null)
                    {
                        var key = string.Join(
                            " ",
                            question.Text.Split(
                                (char[]?)null,
                                StringSplitOptions.RemoveEmptyEntries))
                            .ToUpperInvariant();

                        if (!seen.Add(key))
                        {
                            row.Errors.Add(
                                "Повторюється текст питання в цьому файлі.");
                        }
                    }

                    if (row.Errors.Count == 0)
                        row.Question = question;
                }

                result.Rows.Add(row);
            }
        }

        if (matchedSheets == 0)
        {
            throw new ArgumentException(
                "У файлі не знайдено таблиць із питаннями " +
                "формату Ilearn. Перевірте назви колонок.");
        }

        if (result.Rows.Count == 0)
        {
            throw new ArgumentException(
                "У знайдених таблицях немає питань для імпорту.");
        }

        result.TotalRows = result.Rows.Count;
        result.ValidCount = result.Rows.Count(x => x.IsValid);
        result.InvalidCount = result.TotalRows - result.ValidCount;

        return result;
    }
    private static (int Row, int[] Columns)? FindHeader(
        IXLWorksheet sheet)
    {
        const int maxHeaderRows = 5;
        const int maxStartColumn = 5;
        const int maxScanColumns = 40;

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
        var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;

        for (var rowNumber = 1;
             rowNumber <= Math.Min(lastRow, maxHeaderRows);
             rowNumber++)
        {
            var found = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

            for (var column = 1;
                 column <= Math.Min(lastColumn, maxScanColumns);
                 column++)
            {
                var cell = sheet.Cell(rowNumber, column);

                if (cell.HasFormula)
                    continue;

                var name = NormalizeHeader(cell.GetString());

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                found.TryAdd(name, column);
            }

            var columns = Headers
                .Select(header =>
                    found.TryGetValue(
                        NormalizeHeader(header),
                        out var column)
                        ? column
                        : 0)
                .ToArray();

            var hasRequiredColumns =
                columns[0] > 0 &&
                columns[1] > 0 &&
                columns[2] > 0 &&
                columns[9] > 0;

            if (!hasRequiredColumns)
                continue;

            var firstColumn = columns
                .Where(x => x > 0)
                .Min();

            if (firstColumn > maxStartColumn)
                continue;

            return (rowNumber, columns);
        }

        return null;
    }
    private static string NormalizeHeader(string value)
    {
        var normalized = new string(
            value
                .Trim()
                .Where(char.IsLetterOrDigit)
                .ToArray())
            .ToUpperInvariant();

        for (var i = 1; i <= 6; i++)
        {
            if (normalized == $"ВАРІАНТ{i}" ||
                normalized == $"ВАРІАНТВІДПОВІДІ{i}" ||
                normalized == $"ВІДПОВІДЬ{i}" ||
                normalized == $"OPTION{i}" ||
                normalized == $"ANSWER{i}")
            {
                return $"ВАРІАНТ{i}";
            }
        }

        return normalized switch
        {
            "ТИППИТАННЯ" or
            "ТИПЗАПИТАННЯ" or
            "ТИПЗАВДАННЯ" or
            "QUESTIONTYPE" => "ТИП",

            "ТЕКСТ" or
            "ТЕКСТПИТАННЯ" or
            "ТЕКСТЗАПИТАННЯ" or
            "ТЕКСТЗАВДАННЯ" or
            "ЗАПИТАННЯ" or
            "ЗАВДАННЯ" or
            "ФОРМУЛЮВАННЯ" or
            "QUESTION" => "ПИТАННЯ",

            "БАЛ" or
            "КІЛЬКІСТЬБАЛІВ" or
            "ОЦІНКА" or
            "POINTS" => "БАЛИ",

            "ПРАВИЛЬНАВІДПОВІДЬ" or
            "ПРАВИЛЬНІВІДПОВІДІ" or
            "ПРАВИЛЬНІВАРІАНТИ" or
            "НОМЕРПРАВИЛЬНОЇВІДПОВІДІ" or
            "НОМЕРИПРАВИЛЬНИХВІДПОВІДЕЙ" or
            "ВІРНІВІДПОВІДІ" or
            "ВІДПОВІДЬ" or
            "ВІДПОВІДІ" or
            "КЛЮЧ" or
            "CORRECT" or
            "CORRECTANSWERS" => "ПРАВИЛЬНІ",

            _ => normalized
        };
    }


    private static ImportedQuestionDto? ParseQuestion(string[] cells, List<string> errors)
    {
        var type = cells[0].ToLowerInvariant() switch
        {
            "singlechoice" => QuestionType.SingleChoice,
            "multiplechoice" => QuestionType.MultipleChoice,
            "truefalse" => QuestionType.TrueFalse,
            _ => (QuestionType?)null
        };

        if (type == null)
            errors.Add("Невідомий тип питання. Дозволено SingleChoice, MultipleChoice, TrueFalse.");

        if (string.IsNullOrWhiteSpace(cells[1]))
            errors.Add("Не вказано текст питання.");

        if (!int.TryParse(cells[2], NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var points) || points <= 0)
            errors.Add("Бали мають бути додатним цілим числом.");

        var options = new List<ImportedAnswerOptionDto>();

        if (type == QuestionType.TrueFalse)
        {
            if (cells.Skip(3).Take(6).Any(x => !string.IsNullOrWhiteSpace(x)))
                errors.Add("Для TrueFalse залиште поля варіантів порожніми.");

            var answer = cells[9].Trim().ToLowerInvariant();
            if (answer is not ("так" or "ні" or "true" or "false"))
                errors.Add("Для TrueFalse укажіть «Так» або «Ні».");

            var trueIsCorrect = answer is "так" or "true";
            options.Add(new ImportedAnswerOptionDto
            { Text = "Так", Order = 1, IsCorrect = trueIsCorrect });
            options.Add(new ImportedAnswerOptionDto
            { Text = "Ні", Order = 2, IsCorrect = !trueIsCorrect });
        }
        else if (type is QuestionType.SingleChoice or QuestionType.MultipleChoice)
        {
            var optionTexts = cells.Skip(3).Take(6).ToArray();
            var lastOption = Array.FindLastIndex(optionTexts,
                x => !string.IsNullOrWhiteSpace(x)) + 1;

            if (lastOption < 2 || optionTexts.Take(lastOption).Any(string.IsNullOrWhiteSpace))
                errors.Add("Укажіть щонайменше два варіанти поспіль, без пропусків.");

            var texts = optionTexts.Take(lastOption).ToArray();
            if (texts.Distinct(StringComparer.OrdinalIgnoreCase).Count() != texts.Length)
                errors.Add("Варіанти відповіді не повинні повторюватися.");

            var correct = new HashSet<int>();
            var parts = cells[9].Split(new[] { ';', ',' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length == 0)
                errors.Add("Не вказано правильні варіанти.");
            foreach (var part in parts)
            {
                if (!int.TryParse(part, out var number) || number < 1 ||
                    number > lastOption || !correct.Add(number))
                    errors.Add($"Некоректний або повторений номер правильної відповіді: {part}.");
            }

            if (type == QuestionType.SingleChoice && correct.Count != 1)
                errors.Add("Для SingleChoice потрібно рівно одну правильну відповідь.");

            if (type == QuestionType.MultipleChoice && correct.Count < 2)
                errors.Add("Для MultipleChoice потрібно щонайменше дві правильні відповіді.");

            for (var i = 0; i < lastOption; i++)
                options.Add(new ImportedAnswerOptionDto
                {
                    Text = optionTexts[i],
                    Order = i + 1,
                    IsCorrect = correct.Contains(i + 1)
                });
        }

        if (errors.Count > 0 || type == null)
            return null;

        try
        {
            TestQuestionValidator.Validate(cells[1], type.Value, points,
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
            Text = cells[1],
            Type = type.Value,
            Points = points,
            AnswerOptions = options
        };
    }
}