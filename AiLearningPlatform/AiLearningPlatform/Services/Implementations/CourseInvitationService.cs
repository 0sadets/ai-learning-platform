using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.CourseInvitations;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiLearningPlatform.Services.Implementations
{
    public class CourseInvitationService: ICourseInvitationService
    {
        private readonly IRepository<CourseInvitation>
             _invitationRepository;

        private readonly IRepository<Course>
            _courseRepository;

        private readonly IRepository<Enrollment>
            _enrollmentRepository;

        private readonly UserManager<ApplicationUser>
            _userManager;

        private readonly ICurrentUserService
            _currentUser;
        private readonly IEmailService _emailService;
        private readonly FrontendOptions _frontendOptions;

        public CourseInvitationService(
            IRepository<CourseInvitation> invitationRepository,
            IRepository<Course> courseRepository,
            IRepository<Enrollment> enrollmentRepository,
            UserManager<ApplicationUser> userManager,
            ICurrentUserService currentUser,
            IEmailService emailService,
            IOptions<FrontendOptions> frontendOptions)
        {
            _invitationRepository = invitationRepository;
            _courseRepository = courseRepository;
            _enrollmentRepository = enrollmentRepository;
            _userManager = userManager;
            _currentUser = currentUser;
            _emailService = emailService;
            _frontendOptions = frontendOptions.Value;
        }

        public async Task<CourseInvitationDto> CreateAsync(
           int courseId,
           CreateCourseInvitationDto dto)
        {
            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            if (course.CreatedByUserId != _currentUser.UserId)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до керування запрошеннями цього курсу.");
            }

            if (course.IsArchived)
            {
                throw new InvalidOperationException(
                    "Неможливо створити запрошення для архівованого курсу.");
            }

            if (course.Visibility != CourseVisibility.Private)
            {
                throw new InvalidOperationException(
                    "Запрошення використовуються лише для приватних курсів.");
            }

            var email = dto.Email
                .Trim()
                .ToLowerInvariant();

            var currentUser =
                await _userManager.FindByIdAsync(
                    _currentUser.UserId.ToString());

            if (currentUser?.Email != null &&
                currentUser.Email.Equals(
                    email,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Ви не можете запросити самого себе на власний курс.");
            }

            var invitedUser =
                await _userManager.FindByEmailAsync(email);

            if (invitedUser != null)
            {
                var alreadyEnrolled =
                    await _enrollmentRepository
                        .ExistsAsync(x =>
                            x.CourseId == courseId &&
                            x.UserId == invitedUser.Id);

                if (alreadyEnrolled)
                {
                    throw new InvalidOperationException(
                        "Користувач уже зарахований на цей курс.");
                }
            }

            var hasPendingInvitation =
                await _invitationRepository
                    .ExistsAsync(x =>
                        x.CourseId == courseId &&
                        x.Email == email &&
                        x.Status ==
                        CourseInvitationStatus.Pending);

            if (hasPendingInvitation)
            {
                throw new InvalidOperationException(
                    "Для цього користувача вже існує активне запрошення.");
            }

            var token = GenerateToken();
            var tokenHash = HashToken(token);

            var invitation = new CourseInvitation
            {
                CourseId = courseId,
                Email = email,

                InvitedByUserId =
                    _currentUser.UserId,

                InvitedUserId =
                    invitedUser?.Id,

                TokenHash = tokenHash,

                Status =
                    CourseInvitationStatus.Pending,

                CreatedAt = DateTime.UtcNow,

                ExpiresAt =
                    DateTime.UtcNow.AddDays(7)
            };

            await _invitationRepository
                .AddAsync(invitation);

            await _invitationRepository
                .SaveAsync();

            var invitationUrl =
                $"{_frontendOptions.BaseUrl.TrimEnd('/')}/invitations/{token}";

            var inviterName =
                $"{currentUser.FirstName} {currentUser.LastName}";

            //await _emailService.SendCourseInvitationAsync(
            //    invitation.Email,
            //    course.Title,
            //    inviterName,
            //    invitationUrl);

            return new CourseInvitationDto
            {
                Id = invitation.Id,
                CourseId = invitation.CourseId,
                CourseTitle = course.Title,
                Email = invitation.Email,
                InvitedUserId = invitedUser?.Id,

                InvitedUserName =
                    invitedUser == null
                        ? null
                        : $"{invitedUser.FirstName} {invitedUser.LastName}",

                InvitedByUserId =
                    _currentUser.UserId,

                InvitedByUserName =
                    currentUser == null
                        ? string.Empty
                        : $"{currentUser.FirstName} {currentUser.LastName}",

                Status = invitation.Status,
                CreatedAt = invitation.CreatedAt,
                ExpiresAt = invitation.ExpiresAt,
                RespondedAt = invitation.RespondedAt,

            };
        }

        public async Task<List<CourseInvitationDto>>
    GetCourseInvitationsAsync(int courseId)
        {
            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            if (course.CreatedByUserId != _currentUser.UserId)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до запрошень цього курсу.");
            }

            var invitations = await _invitationRepository
                .Query()
                .Include(x => x.Course)
                .Include(x => x.InvitedByUser)
                .Include(x => x.InvitedUser)
                .Where(x => x.CourseId == courseId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return invitations
                .Select(MapInvitation)
                .ToList();
        }
        public async Task<List<CourseInvitationDto>>
    GetMyInvitationsAsync()
        {
            var userId = _currentUser.UserId;

            var user = await _userManager
                .FindByIdAsync(userId.ToString());

            if (user == null)
            {
                throw new KeyNotFoundException(
                    "Користувача не знайдено.");
            }

            var email = user.Email?.Trim().ToLowerInvariant();

            var invitations = await _invitationRepository
                .Query()
                .Include(x => x.Course)
                .Include(x => x.InvitedByUser)
                .Include(x => x.InvitedUser)
                .Where(x =>
                    x.InvitedUserId == userId ||
                    (
                        x.InvitedUserId == null &&
                        x.Email == email
                    ))
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return invitations
                .Select(MapInvitation)
                .ToList();
        }
        private static CourseInvitationDto MapInvitation(
    CourseInvitation invitation)
        {
            return new CourseInvitationDto
            {
                Id = invitation.Id,
                CourseId = invitation.CourseId,
                CourseTitle = invitation.Course.Title,

                Email = invitation.Email,

                InvitedUserId = invitation.InvitedUserId,

                InvitedUserName =
                    invitation.InvitedUser == null
                        ? null
                        : $"{invitation.InvitedUser.FirstName} {invitation.InvitedUser.LastName}",

                InvitedByUserId =
                    invitation.InvitedByUserId,

                InvitedByUserName =
                    invitation.InvitedByUser == null
                        ? string.Empty
                        : $"{invitation.InvitedByUser.FirstName} {invitation.InvitedByUser.LastName}",

                Status = invitation.Status,
                CreatedAt = invitation.CreatedAt,
                ExpiresAt = invitation.ExpiresAt,
                RespondedAt = invitation.RespondedAt
            };
        }

        public async Task AcceptAsync(int invitationId)
        {
            var userId = _currentUser.UserId;

            var currentUser = await _userManager
                .FindByIdAsync(userId.ToString());

            if (currentUser == null)
            {
                throw new KeyNotFoundException(
                    "Користувача не знайдено.");
            }

            var invitation = await _invitationRepository
                .Query()
                .Include(x => x.Course)
                .FirstOrDefaultAsync(x => x.Id == invitationId);

            if (invitation == null)
            {
                throw new KeyNotFoundException(
                    "Запрошення не знайдено.");
            }

            if (invitation.Status != CourseInvitationStatus.Pending)
            {
                throw new InvalidOperationException(
                    "Це запрошення вже не є активним.");
            }

            if (invitation.ExpiresAt <= DateTime.UtcNow)
            {
                invitation.Status =
                    CourseInvitationStatus.Expired;

                await _invitationRepository.UpdateAsync(invitation);
                await _invitationRepository.SaveAsync();

                throw new InvalidOperationException(
                    "Термін дії запрошення закінчився.");
            }

            var normalizedEmail =
                currentUser.Email?.Trim().ToLowerInvariant();

            var invitationBelongsToUser =
                invitation.InvitedUserId == userId ||
                (
                    invitation.InvitedUserId == null &&
                    invitation.Email == normalizedEmail
                );

            if (!invitationBelongsToUser)
            {
                throw new ForbiddenException(
                    "Це запрошення призначене іншому користувачу.");
            }

            if (invitation.Course.IsArchived)
            {
                throw new InvalidOperationException(
                    "Неможливо приєднатися до архівованого курсу.");
            }

            var alreadyEnrolled =
                await _enrollmentRepository.ExistsAsync(x =>
                    x.CourseId == invitation.CourseId &&
                    x.UserId == userId);

            if (alreadyEnrolled)
            {
                throw new InvalidOperationException(
                    "Ви вже зараховані на цей курс.");
            }

            var enrollment = new Enrollment
            {
                CourseId = invitation.CourseId,
                UserId = userId,
                EnrolledAt = DateTime.UtcNow,
                Source = EnrollmentSource.Invitation
            };

            await _enrollmentRepository.AddAsync(enrollment);

            invitation.Status =
                CourseInvitationStatus.Accepted;

            invitation.RespondedAt = DateTime.UtcNow;

            // Якщо invitation створювався до реєстрації користувача
            if (!invitation.InvitedUserId.HasValue)
            {
                invitation.InvitedUserId = userId;
            }

            await _invitationRepository.UpdateAsync(invitation);

            await _invitationRepository.SaveAsync();
        }

        public async Task DeclineAsync(int invitationId)
        {
            var userId = _currentUser.UserId;

            var currentUser = await _userManager
                .FindByIdAsync(userId.ToString());

            if (currentUser == null)
            {
                throw new KeyNotFoundException(
                    "Користувача не знайдено.");
            }

            var invitation = await _invitationRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == invitationId);

            if (invitation == null)
            {
                throw new KeyNotFoundException(
                    "Запрошення не знайдено.");
            }

            if (invitation.Status != CourseInvitationStatus.Pending)
            {
                throw new InvalidOperationException(
                    "Це запрошення вже не є активним.");
            }

            if (invitation.ExpiresAt <= DateTime.UtcNow)
            {
                invitation.Status =
                    CourseInvitationStatus.Expired;

                await _invitationRepository.UpdateAsync(invitation);
                await _invitationRepository.SaveAsync();

                throw new InvalidOperationException(
                    "Термін дії запрошення закінчився.");
            }

            var normalizedEmail =
                currentUser.Email?.Trim().ToLowerInvariant();

            var invitationBelongsToUser =
                invitation.InvitedUserId == userId ||
                (
                    invitation.InvitedUserId == null &&
                    invitation.Email == normalizedEmail
                );

            if (!invitationBelongsToUser)
            {
                throw new ForbiddenException(
                    "Це запрошення призначене іншому користувачу.");
            }

            invitation.Status =
                CourseInvitationStatus.Declined;

            invitation.RespondedAt =
                DateTime.UtcNow;

            if (!invitation.InvitedUserId.HasValue)
            {
                invitation.InvitedUserId = userId;
            }

            await _invitationRepository.UpdateAsync(invitation);
            await _invitationRepository.SaveAsync();
        }

        public async Task CancelAsync(
    int courseId,
    int invitationId)
        {
            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            if (course.CreatedByUserId != _currentUser.UserId)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до керування запрошеннями цього курсу.");
            }

            var invitation = await _invitationRepository
                .Query()
                .FirstOrDefaultAsync(x =>
                    x.Id == invitationId &&
                    x.CourseId == courseId);

            if (invitation == null)
            {
                throw new KeyNotFoundException(
                    "Запрошення не знайдено.");
            }

            if (invitation.Status != CourseInvitationStatus.Pending)
            {
                throw new InvalidOperationException(
                    "Скасувати можна лише активне запрошення.");
            }

            invitation.Status =
                CourseInvitationStatus.Cancelled;

            invitation.RespondedAt =
                DateTime.UtcNow;

            await _invitationRepository.UpdateAsync(invitation);
            await _invitationRepository.SaveAsync();
        }

        public async Task<InvitationDetailsDto> GetByTokenAsync(
    string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new KeyNotFoundException(
                    "Запрошення не знайдено.");
            }

            var tokenHash = HashToken(token);

            var invitation = await _invitationRepository
                .Query()
                .Include(x => x.Course)
                .Include(x => x.InvitedByUser)
                .FirstOrDefaultAsync(x =>
                    x.TokenHash == tokenHash);

            if (invitation == null)
            {
                throw new KeyNotFoundException(
                    "Запрошення не знайдено.");
            }

            var isExpired =
                invitation.ExpiresAt <= DateTime.UtcNow;

            return new InvitationDetailsDto
            {
                Id = invitation.Id,
                CourseTitle = invitation.Course.Title,
                CourseDescription =
                    invitation.Course.Description,

                InvitedByUserName =
                    $"{invitation.InvitedByUser.FirstName} " +
                    $"{invitation.InvitedByUser.LastName}",

                Status = isExpired &&
                         invitation.Status ==
                             CourseInvitationStatus.Pending
                    ? CourseInvitationStatus.Expired
                    : invitation.Status,

                ExpiresAt = invitation.ExpiresAt,
                IsExpired = isExpired
            };
        }
        // HELPERS
        private static string GenerateToken()
        {
            return Convert.ToHexString(
                System.Security.Cryptography.RandomNumberGenerator
                    .GetBytes(32));
        }
        private static string HashToken(string token)
        {
            var bytes =
                System.Security.Cryptography.SHA256.HashData(
                    System.Text.Encoding.UTF8.GetBytes(token));

            return Convert.ToHexString(bytes);
        }
    }
}
