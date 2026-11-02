using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.CourseMaterials;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;

namespace AiLearningPlatform.Services.Implementations
{
    public class CourseMaterialService : ICourseMaterialService
    {
        private readonly IRepository<CourseMaterial> _materialRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly ICourseAccessService _courseAccess;
        public CourseMaterialService(
            IRepository<CourseMaterial> materialRepository,
            IFileStorageService fileStorageService,
            ICourseAccessService courseAccess)
        {
            _materialRepository = materialRepository;
            _fileStorageService = fileStorageService;
            _courseAccess = courseAccess;
        }

        //DELETE
        public async Task DeleteAsync(
            int courseId,
            int materialId)
        {
         
            await _courseAccess.GetOwnedAsync(courseId);

            var material = await _materialRepository
                .Query()
                .FirstOrDefaultAsync(x =>
                    x.Id == materialId &&
                    x.CourseId == courseId);

            if (material == null)
            {
                throw new KeyNotFoundException(
                    "Навчальний матеріал не знайдено.");
            }

            var storageKey = material.StorageKey;

            _materialRepository.Delete(material);

            await _materialRepository.SaveAsync();

            if (!string.IsNullOrWhiteSpace(storageKey))
            {
                await _fileStorageService.DeleteAsync(storageKey);
            }
        }

        // GET
        public async Task<List<CourseMaterialDto>> GetByCourseIdAsync(
            int courseId)
        {
            await _courseAccess.GetForContentReadAsync(courseId);

            var materials = await _materialRepository
                .Query()
                .Where(x => x.CourseId == courseId)
                .OrderBy(x => x.Order)
                .ThenBy(x => x.CreatedAt)
                .ToListAsync();

            return materials
                .Select(Map)
                .ToList();
        }

        // CREATE
        public async Task<CourseMaterialDto> CreateAsync(
            int courseId,
            CreateCourseMaterialDto dto)
        {

            await _courseAccess.GetOwnedAsync(courseId);

            ValidateMaterial(dto);

            var nextOrder =
                await _materialRepository
                    .Query()
                    .Where(x => x.CourseId == courseId)
                    .Select(x => (int?)x.Order)
                    .MaxAsync() ?? 0;

            var material = new CourseMaterial
            {
                CourseId = courseId,
                Title = dto.Title.Trim(),
                Type = dto.Type,
                Order = nextOrder + 1,
                CreatedAt = DateTime.UtcNow
            };

            switch (dto.Type)
            {
                case CourseMaterialType.Text:
                    material.TextContent =
                        dto.TextContent!.Trim();
                    break;

                case CourseMaterialType.Link:
                    material.Url =
                        dto.Url!.Trim();
                    break;

                case CourseMaterialType.File:
                    await UploadFileAsync(
                        material,
                        dto.File!,
                        courseId);
                    break;

                default:
                    throw new InvalidOperationException(
                        "Невідомий тип навчального матеріалу.");
            }

            await _materialRepository.AddAsync(material);
            await _materialRepository.SaveAsync();

            return Map(material);
        }
        public async Task<CourseMaterialDto> UpdateAsync(
            int courseId,
            int materialId,
            UpdateCourseMaterialDto dto)
        {
            await _courseAccess.GetOwnedAsync(courseId);

            var material = await _materialRepository
                .Query()
                .FirstOrDefaultAsync(x =>
                    x.Id == materialId &&
                    x.CourseId == courseId);

            if (material == null)
            {
                throw new KeyNotFoundException(
                    "Навчальний матеріал не знайдено.");
            }

            material.Title = dto.Title.Trim();

            string? oldStorageKey = null;

            switch (material.Type)
            {
                case CourseMaterialType.Text:
                    {
                        if (string.IsNullOrWhiteSpace(dto.TextContent))
                        {
                            throw new InvalidOperationException(
                                "Для текстового матеріалу необхідно вказати текст.");
                        }

                        material.TextContent =
                            dto.TextContent.Trim();

                        break;
                    }

                case CourseMaterialType.Link:
                    {
                        if (string.IsNullOrWhiteSpace(dto.Url))
                        {
                            throw new InvalidOperationException(
                                "Для матеріалу-посилання необхідно вказати URL.");
                        }

                        if (!Uri.TryCreate(
                                dto.Url,
                                UriKind.Absolute,
                                out var uri) ||
                            (uri.Scheme != Uri.UriSchemeHttp &&
                             uri.Scheme != Uri.UriSchemeHttps))
                        {
                            throw new InvalidOperationException(
                                "Некоректне посилання.");
                        }

                        material.Url = dto.Url.Trim();

                        break;
                    }

                case CourseMaterialType.File:
                    {
                        if (dto.File != null)
                        {
                            oldStorageKey =
                                await ReplaceFileAsync(
                                    material,
                                    dto.File,
                                    courseId);
                        }

                        break;
                    }

                default:
                    throw new InvalidOperationException(
                        "Невідомий тип навчального матеріалу.");
            }

            await _materialRepository.UpdateAsync(material);
            await _materialRepository.SaveAsync();

            if (!string.IsNullOrWhiteSpace(oldStorageKey))
            {
                await _fileStorageService.DeleteAsync(
                    oldStorageKey);
            }

            return Map(material);
        }
        // HELPERS

        private async Task<string?> ReplaceFileAsync(
            CourseMaterial material,
            IFormFile file,
            int courseId)
        {
            const long maxFileSize = 20 * 1024 * 1024;

            if (file.Length == 0)
            {
                throw new InvalidOperationException(
                    "Файл порожній.");
            }

            if (file.Length > maxFileSize)
            {
                throw new InvalidOperationException(
                    "Максимальний розмір файлу — 20 MB.");
            }

            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            var pageCount = GetPdfPageCount(file);

            var newStorageKey =
                $"courses/{courseId}/materials/{Guid.NewGuid()}{extension}";

            await _fileStorageService.UploadAsync(
                file,
                newStorageKey);

            var oldStorageKey = material.StorageKey;

            material.StorageKey = newStorageKey;
            material.OriginalFileName =
                Path.GetFileName(file.FileName);

            material.ContentType =
                extension == ".txt"
                    ? "text/plain; charset=utf-8"
                    : file.ContentType;

            material.FileSize = file.Length;
            material.PageCount = pageCount;

            return oldStorageKey;
        }
        private static void ValidateMaterial(
            CreateCourseMaterialDto dto)
        {
            switch (dto.Type)
            {
                case CourseMaterialType.Text:

                    if (string.IsNullOrWhiteSpace(dto.TextContent))
                    {
                        throw new InvalidOperationException(
                            "Для текстового матеріалу необхідно вказати текст.");
                    }

                    break;

                case CourseMaterialType.Link:

                    if (string.IsNullOrWhiteSpace(dto.Url))
                    {
                        throw new InvalidOperationException(
                            "Для матеріалу-посилання необхідно вказати URL.");
                    }

                    if (!Uri.TryCreate(
                            dto.Url,
                            UriKind.Absolute,
                            out var uri) ||
                        (uri.Scheme != Uri.UriSchemeHttp &&
                         uri.Scheme != Uri.UriSchemeHttps))
                    {
                        throw new InvalidOperationException(
                            "Некоректне посилання.");
                    }

                    break;

                case CourseMaterialType.File:

                    if (dto.File == null ||
                        dto.File.Length == 0)
                    {
                        throw new InvalidOperationException(
                            "Для матеріалу типу File необхідно передати файл.");
                    }

                    break;

                default:

                    throw new InvalidOperationException(
                        "Невідомий тип навчального матеріалу.");
            }


        }

        private async Task UploadFileAsync(
           CourseMaterial material,
           IFormFile file,
           int courseId)
        {
            const long maxFileSize = 20 * 1024 * 1024;

            if (file.Length == 0)
            {
                throw new InvalidOperationException(
                    "Файл порожній.");
            }

            if (file.Length > maxFileSize)
            {
                throw new InvalidOperationException(
                    "Максимальний розмір файлу — 20 MB.");
            }

            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            // Визначаємо кількість сторінок до завантаження в R2.
            var pageCount = GetPdfPageCount(file);

            var storageKey =
                $"courses/{courseId}/materials/{Guid.NewGuid()}{extension}";

            await _fileStorageService.UploadAsync(
                file,
                storageKey);

            material.StorageKey = storageKey;
            material.OriginalFileName = file.FileName;

            material.ContentType =
                extension == ".txt"
                    ? "text/plain; charset=utf-8"
                    : file.ContentType;

            material.FileSize = file.Length;
            material.PageCount = pageCount;
        }

        private CourseMaterialDto Map(
            CourseMaterial material)
        {
            string? fileUrl = null;

            if (!string.IsNullOrWhiteSpace(
                    material.StorageKey))
            {
                fileUrl =
                    _fileStorageService.GetPresignedUrl(
                        material.StorageKey,
                        TimeSpan.FromMinutes(30));
            }

            return new CourseMaterialDto
            {
                Id = material.Id,
                CourseId = material.CourseId,
                Title = material.Title,
                Type = material.Type,

                TextContent = material.TextContent,
                Url = material.Url,

                FileUrl = fileUrl,
                OriginalFileName = material.OriginalFileName,
                ContentType = material.ContentType,
                FileSize = material.FileSize,

                PageCount = material.PageCount,

                Order = material.Order,
                CreatedAt = material.CreatedAt
            };
        }
        // PRIVATE HELPERS
        private static int? GetPdfPageCount(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            if (extension != ".pdf")
                return null;

            try
            {
                using var stream = file.OpenReadStream();
                using var document = PdfDocument.Open(stream);

                return document.NumberOfPages;
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is InvalidOperationException ||
                ex is ArgumentException)
            {
                throw new InvalidOperationException(
                    "Не вдалося визначити кількість сторінок PDF-файлу.",
                    ex);
            }
        }
    }
}