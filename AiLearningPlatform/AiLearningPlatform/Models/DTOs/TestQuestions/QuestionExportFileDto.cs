namespace AiLearningPlatform.Models.DTOs.TestQuestions
{
 
    public sealed record QuestionExportFileDto(
        byte[] Content,
        string ContentType,
        string FileName);
}
