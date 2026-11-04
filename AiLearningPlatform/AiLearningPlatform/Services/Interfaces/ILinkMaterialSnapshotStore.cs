
using AiLearningPlatform.Models.Domain.Entities;

namespace AiLearningPlatform.Services.Interfaces;

public interface ILinkMaterialSnapshotStore
{

    Task<string> GetOrCreateTextAsync(
        CourseMaterial material,
        Func<CancellationToken, Task<string>> extractText,
        CancellationToken cancellationToken = default,
        bool forceRefresh = false);

}
