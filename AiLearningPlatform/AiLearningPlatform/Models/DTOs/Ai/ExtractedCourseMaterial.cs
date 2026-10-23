using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.Ai
{
    public sealed record TextChunk(
       int Index, //Порядковий номер фрагмента
       int StartOffset, //Початкова позиція в нормалізованому тексті
       int EndOffset, //Позиція кінця фрагмента, не включно
       string Text //Вміст фрагмента
   );

    public sealed record TextChunkingResult(
        int CharacterCount,
        IReadOnlyList<TextChunk> Chunks
    );

    public sealed record ExtractedCourseMaterial(
        int MaterialId,
        string Title,
        CourseMaterialType Type,
        int CharacterCount,
        IReadOnlyList<TextChunk> Chunks
    );
}
