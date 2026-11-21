
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Infrastructure.Data.Seeders
{
    public sealed class DemoDataSeeder
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DemoDataSeeder> _logger;

        public DemoDataSeeder(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger<DemoDataSeeder> logger)
        {
            _db = db;
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SeedAsync(
            CancellationToken cancellationToken = default)
        {
            var password = _configuration["DemoSeed:Password"];

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Не налаштовано DemoSeed:Password.");
            }

            ValidateDefinitions();

            await using var transaction =
                await _db.Database.BeginTransactionAsync(
                    cancellationToken);

            var usersByEmail =
                new Dictionary<string, ApplicationUser>(
                    StringComparer.OrdinalIgnoreCase);

            var createdUsers = 0;
            var createdCourses = 0;
            var createdEnrollments = 0;

            foreach (var definition in DemoSeedDefinitions.Users)
            {
                var user = await _userManager.FindByEmailAsync(
                    definition.Email);

                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        FirstName = definition.FirstName,
                        LastName = definition.LastName,
                        Email = definition.Email,
                        UserName = definition.Email,
                        EmailConfirmed = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    var result = await _userManager.CreateAsync(
                        user,
                        password);

                    if (!result.Succeeded)
                    {
                        var errors = string.Join(
                            "; ",
                            result.Errors.Select(x => x.Description));

                        throw new InvalidOperationException(
                            $"Помилка створення {definition.Email}: {errors}");
                    }

                    createdUsers++;
                }

                usersByEmail.Add(definition.Email, user);
            }

            foreach (var definition in DemoSeedDefinitions.Courses)
            {
                var owner = usersByEmail[definition.OwnerEmail];

                var course = await _db.Courses
                    .SingleOrDefaultAsync(
                        x => x.SeedKey == definition.Key,
                        cancellationToken);

                if (course == null)
                {
                    var titleExists = await _db.Courses
                        .AnyAsync(
                            x => x.CreatedByUserId == owner.Id &&
                                 x.Title == definition.Title,
                            cancellationToken);

                    if (titleExists)
                    {
                        _logger.LogWarning(
                            "Пропущено курс {Title}: назва вже існує в автора {Email}, але SeedKey відсутній.",
                            definition.Title,
                            definition.OwnerEmail);

                        continue;
                    }

                    course = new Course
                    {
                        SeedKey = definition.Key,
                        Title = definition.Title,
                        Description = definition.Description,
                        CreatedByUserId = owner.Id,
                        Visibility = definition.Visibility,
                        CreatedAt = DateTime.UtcNow,
                        IsArchived = false
                    };

                    _db.Courses.Add(course);

                    await _db.SaveChangesAsync(
                        cancellationToken);

                    createdCourses++;
                }

                if (course.CreatedByUserId != owner.Id)
                {
                    _logger.LogWarning(
                        "Пропущено учасників курсу {SeedKey}: автор курсу був змінений.",
                        definition.Key);

                    continue;
                }

                if (course.IsArchived)
                {
                    _logger.LogInformation(
                        "Пропущено учасників архівованого курсу {SeedKey}.",
                        definition.Key);

                    continue;
                }

                var enrolledUserIds = (await _db.Enrollments
                    .AsNoTracking()
                    .Where(x => x.CourseId == course.Id)
                    .Select(x => x.UserId)
                    .ToListAsync(cancellationToken))
                    .ToHashSet();

                var enrollmentSource =
                    course.Visibility == CourseVisibility.Public
                        ? EnrollmentSource.SelfEnrolled
                        : EnrollmentSource.Invitation;

                foreach (var email in definition.ParticipantEmails)
                {
                    var participant = usersByEmail[email];

                    if (participant.Id == course.CreatedByUserId)
                    {
                        continue;
                    }

                    if (!enrolledUserIds.Add(participant.Id))
                    {
                        continue;
                    }

                    _db.Enrollments.Add(new Enrollment
                    {
                        CourseId = course.Id,
                        UserId = participant.Id,
                        Source = enrollmentSource,
                        EnrolledAt = DateTime.UtcNow
                    });

                    createdEnrollments++;
                }

                await _db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Demo seed completed. Users: {Users}, Courses: {Courses}, Enrollments: {Enrollments}.",
                createdUsers,
                createdCourses,
                createdEnrollments);
        }

        private static void ValidateDefinitions()
        {
            var users = DemoSeedDefinitions.Users;
            var courses = DemoSeedDefinitions.Courses;

            var duplicateEmail = users
                .GroupBy(x => x.Email, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(x => x.Count() > 1);

            if (duplicateEmail != null)
            {
                throw new InvalidOperationException(
                    $"Повторний email у сідері: {duplicateEmail.Key}");
            }

            var duplicateKey = courses
                .GroupBy(x => x.Key, StringComparer.Ordinal)
                .FirstOrDefault(x => x.Count() > 1);

            if (duplicateKey != null)
            {
                throw new InvalidOperationException(
                    $"Повторний SeedKey: {duplicateKey.Key}");
            }

            var emails = users
                .Select(x => x.Email)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var course in courses)
            {
                if (!emails.Contains(course.OwnerEmail))
                {
                    throw new InvalidOperationException(
                        $"Автор курсу {course.Key} відсутній у списку.");
                }

                foreach (var email in course.ParticipantEmails)
                {
                    if (!emails.Contains(email))
                    {
                        throw new InvalidOperationException(
                            $"Учасник {email} курсу {course.Key} відсутній у списку.");
                    }
                }
            }
        }
    }
}
