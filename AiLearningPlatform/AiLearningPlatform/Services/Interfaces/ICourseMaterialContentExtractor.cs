using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.Ai;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ICourseMaterialContentExtractor
    {

        Task<ExtractedCourseMaterial> ExtractAsync(
            CourseMaterial material,
            CancellationToken cancellationToken = default,
            PdfPageRangeDto? pdfPageRange = null);


        Task RefreshLinkSnapshotAsync(
            CourseMaterial material,
            CancellationToken cancellationToken = default);


    }
}
