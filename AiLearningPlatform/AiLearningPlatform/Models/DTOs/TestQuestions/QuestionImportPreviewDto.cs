using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.TestQuestions;

public sealed class QuestionImportPreviewDto
{
    public int TotalRows { get; set; }
    public int ValidCount { get; set; }
    public int InvalidCount { get; set; }
    public List<QuestionImportRowDto> Rows { get; set; } = new();
    public List<string> SkippedSheets { get; set; } = new();

}

public sealed class QuestionImportRowDto
{
    public string SheetName { get; set; } = "";
    public int RowNumber { get; set; }

    public bool IsValid => Errors.Count == 0 && Question != null;

    public List<string> Errors { get; set; } = new();
    public ImportedQuestionDto? Question { get; set; }

    public List<string> Warnings { get; set; } = new();
}

public sealed class ImportedQuestionDto
{
    public string Text { get; set; } = "";
    public QuestionType Type { get; set; }
    public int Points { get; set; }
    public List<ImportedAnswerOptionDto> AnswerOptions { get; set; } = new();
    public bool IsAiGenerated { get; set; } = false;
    public List<int> KnowledgeConceptIds { get; set; } = new();
    public int? SourceMaterialId { get; set; }
    public string? SourceMaterialTitle { get; set; }
    public int? SourceChunkIndex { get; set; }
    public string? SourceExcerpt { get; set; }
}

public sealed class ImportedAnswerOptionDto
{
    public string Text { get; set; } = "";
    public bool IsCorrect { get; set; }
    public int Order { get; set; }
}
