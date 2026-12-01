using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Infrastructure.Middlewares;
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Infrastructure.Repositories.Implementations;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Services.Implementations;
using AiLearningPlatform.Services.Interfaces;
using Amazon.S3;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using System.Threading.RateLimiting;
using AiLearningPlatform.Services.BackgroundJobs;
using AiLearningPlatform.Services.Implementations.Links;
using AiLearningPlatform.Infrastructure.Data.Seeders;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    options.JsonSerializerOptions.WriteIndented = true;
});
// front options
builder.Services.Configure<FrontendOptions>(
    builder.Configuration.GetSection("Frontend"));

// email service
builder.Services.Configure<EmailOptions>(
    builder.Configuration.GetSection("Email"));

// ai options
builder.Services.Configure<AiOptions>(
    builder.Configuration.GetSection(AiOptions.SectionName));


builder.Services.Configure<AiContentProcessingOptions>(
    builder.Configuration.GetSection(
        AiContentProcessingOptions.SectionName));

builder.Services.AddHttpClient<IEmailService, EmailService>();

// R2
builder.Services.Configure<CloudflareR2Options>(
    builder.Configuration.GetSection(
        CloudflareR2Options.SectionName));


var r2Settings = builder.Configuration
    .GetSection(CloudflareR2Options.SectionName)
    .Get<CloudflareR2Options>()
    ?? throw new InvalidOperationException(
        "Cloudflare R2 settings are not configured.");

builder.Services.AddSingleton<IAmazonS3>(_ =>
{
    var config = new AmazonS3Config
    {
        ServiceURL = r2Settings.ServiceUrl,
        ForcePathStyle = true,

        RequestChecksumCalculation =
            Amazon.Runtime.RequestChecksumCalculation.WHEN_REQUIRED,

        ResponseChecksumValidation =
            Amazon.Runtime.ResponseChecksumValidation.WHEN_REQUIRED
    };

    return new AmazonS3Client(
        r2Settings.AccessKey,
        r2Settings.SecretKey,
        config);
});


// IDENTITY
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<int>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
// JWT
var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JWT settings are not configured.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            jwtSettings.Key)),

                ClockSkew = TimeSpan.Zero
            };
    });

builder.Services.AddAuthorization();
// ліміт на аі запити
var aiRequestsPerHour =
    builder.Environment.IsDevelopment() ? 30 : 20;
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (
        context,
        cancellationToken) =>
    {
        var response = context.HttpContext.Response;

        response.StatusCode =
            StatusCodes.Status429TooManyRequests;

        await response.WriteAsJsonAsync(
            new
            {
                message = "Перевищено ліміт AI-генерацій. " +
                          "Спробуй пізніше."
            },
            cancellationToken: cancellationToken);
    };

    options.AddPolicy("ai-generation", httpContext =>
    {
        // Ідентифікуємо користувача за JWT
        var userId =
            httpContext.User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value
            ?? httpContext.User.FindFirst("sub")?.Value
            ?? "unidentified-user";

        // Максимум 3 генерації на годину
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: userId,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = aiRequestsPerHour,
                Window = TimeSpan.FromHours(1),
                AutoReplenishment = true,

                QueueLimit = 0,
                QueueProcessingOrder =
                    QueueProcessingOrder.OldestFirst
            });
    });
});



builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
// Generic Repository
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
// SERVICES
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IFileStorageService, R2FileStorageService>();
builder.Services.AddScoped<ICourseInvitationService, CourseInvitationService>();
builder.Services.AddScoped<ICourseMaterialService, CourseMaterialService>();
builder.Services.AddScoped<ICourseAccessService, CourseAccessService>();
builder.Services.AddScoped<ITestService, TestService>();
builder.Services.AddScoped<ITestQuestionService, TestQuestionService>();
builder.Services.AddScoped<ITestAttemptService, TestAttemptService>();
builder.Services.AddScoped<ITextChunkingService, TextChunkingService>();
builder.Services.AddScoped<ICourseMaterialContentExtractor, CourseMaterialContentExtractor>();
builder.Services.AddScoped<IAiTestGenerationService, AiTestGenerationService>();
builder.Services.AddScoped<IHtmlLearningContentExtractor,  HtmlLearningContentExtractor>();
builder.Services.AddScoped<ILinkMaterialSnapshotStore, LinkMaterialSnapshotStore<ApplicationDbContext>>();
builder.Services.AddScoped<ILinkLearningContentService, LinkLearningContentService>();
builder.Services.AddScoped<IKnowledgeGraphGenerationService, KnowledgeGraphGenerationService>();
builder.Services.AddScoped<IKnowledgeGraphCrossChunkRelationService, KnowledgeGraphCrossChunkRelationService>();
builder.Services.AddScoped<IKnowledgeGraphCrossChunkRelationValidator, KnowledgeGraphCrossChunkRelationValidator>();
builder.Services.AddScoped<IKnowledgeGraphService, KnowledgeGraphService>();
builder.Services.AddScoped<IKnowledgeTopicGenerationService, KnowledgeTopicGenerationService>();
builder.Services.AddScoped<IKnowledgeTopicService, KnowledgeTopicService>();
builder.Services.AddScoped<IKnowledgeConceptMatchingService, KnowledgeConceptMatchingService>();
builder.Services.AddScoped<IKnowledgeGraphRelationEnrichmentService, KnowledgeGraphRelationEnrichmentService>();
builder.Services.AddScoped<IKnowledgeGraphEditingService,  KnowledgeGraphEditingService>();
builder.Services.AddScoped<IKnowledgeGraphSourceStateService, KnowledgeGraphSourceStateService>();
builder.Services.AddScoped<QuestionConceptBindingService>();
builder.Services.AddScoped<QuestionConceptSuggestionService>();
builder.Services.AddScoped<IStudentKnowledgeAnalyticsService, StudentKnowledgeAnalyticsService>();
builder.Services.AddScoped<ITeacherKnowledgeAnalyticsService, TeacherKnowledgeAnalyticsService>();
builder.Services.AddScoped<DemoDataSeeder>();
builder.Services.AddScoped<ITestQuestionImportService, TestQuestionImportService>();
builder.Services.AddScoped<ITestQuestionExportService, TestQuestionExportService>();



builder.Services.AddHttpClient<
    ILinkContentFetcher,
    LinkContentFetcher>(client =>
    {
        client.Timeout = Timeout.InfiniteTimeSpan;

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Ilearn/1.0");
    })
    .ConfigurePrimaryHttpMessageHandler(
        () => LinkContentFetcher.CreateSafeHandler());


// Керування завданнями AI-генерації
builder.Services.AddScoped< IAiGenerationJobService, AiGenerationJobService<ApplicationDbContext>>();

// Атомарне захоплення, heartbeat та прогрес
builder.Services.AddScoped< IAiGenerationJobLeaseService,  AiGenerationJobLeaseService<ApplicationDbContext>>();

builder.Services.AddScoped<
    IAiGenerationJobProcessor,
    AiGenerationJobProcessor<ApplicationDbContext>>();

if (builder.Configuration.GetValue<bool>(
        "Ai:BackgroundGenerationEnabled"))
{
    builder.Services.AddHostedService<
        AiGenerationWorker>();
}


builder.Services.AddHttpClient<
    ILlmService,
    OpenAiCompatibleLlmService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(120);
    });




builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter JWT token"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});


var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? throw new InvalidOperationException(
        "CORS allowed origins are not configured.");

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});


var app = builder.Build();
if (app.Configuration.GetValue<bool>("DemoSeed:Enabled"))
{
    if (!app.Environment.IsDevelopment() &&
        !app.Configuration.GetValue<bool>(
            "DemoSeed:AllowOutsideDevelopment"))
    {
        throw new InvalidOperationException(
            "Demo seed outside Development is not allowed.");
    }

    using var scope = app.Services.CreateScope();

    var seeder = scope.ServiceProvider
        .GetRequiredService<DemoDataSeeder>();

    await seeder.SeedAsync();
}
// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
app.UseSwagger();
app.UseSwaggerUI();
//}

//app.UseHttpsRedirection();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseRouting();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();


app.Run();
