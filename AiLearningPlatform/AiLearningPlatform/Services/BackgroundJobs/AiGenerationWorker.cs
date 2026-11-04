
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Services.Interfaces;

namespace AiLearningPlatform.Services.BackgroundJobs;

public sealed class AiGenerationWorker : BackgroundService
{
    private static readonly TimeSpan PollInterval =
        TimeSpan.FromSeconds(15);

    private static readonly TimeSpan HeartbeatInterval =
        TimeSpan.FromSeconds(20);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AiGenerationWorker> _logger;

    public AiGenerationWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<AiGenerationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "AI generation worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                AiGenerationJob? job;

                // Окремий scope для захоплення job.
                await using (var scope =
                    _scopeFactory.CreateAsyncScope())
                {
                    var leaseService = scope.ServiceProvider
                        .GetRequiredService<
                            IAiGenerationJobLeaseService>();

                    job = await leaseService.TryAcquireNextAsync(
                        stoppingToken);
                }

                if (job == null)
                {
                    await Task.Delay(
                        PollInterval,
                        stoppingToken);

                    continue;
                }

                await ProcessJobAsync(
                    job,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "AI generation worker loop failed.");

                await Task.Delay(
                    PollInterval,
                    stoppingToken);
            }
        }

        _logger.LogInformation(
            "AI generation worker stopped.");
    }

    private async Task ProcessJobAsync(
        AiGenerationJob job,
        CancellationToken stoppingToken)
    {
        if (job.LeaseToken is not Guid leaseToken)
        {
            _logger.LogError(
                "Acquired job {JobId} has no lease token.",
                job.Id);

            return;
        }

        using var jobCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                stoppingToken);

        // Heartbeat працює паралельно, але
        // з окремим DbContext у власному scope.
        var heartbeatTask = RunHeartbeatAsync(
            job.Id,
            leaseToken,
            jobCancellation);

        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var processor = scope.ServiceProvider
                .GetRequiredService<IAiGenerationJobProcessor>();

            var leaseService = scope.ServiceProvider
                .GetRequiredService<
                    IAiGenerationJobLeaseService>();

            await processor.ProcessAsync(
                job,
                jobCancellation.Token);

            // Генератор завершив роботу.
            // Фінальний ResultJson уже збережений.
            var completed = await leaseService.CompleteAsync(
                job.Id,
                leaseToken,
                jobCancellation.Token);

            if (!completed)
            {
                _logger.LogWarning(
                    "Could not complete AI job {JobId}. " +
                    "Lease may have been lost or " +
                    "cancellation requested.",
                    job.Id);

                // Якщо причиною було скасування,
                // підтверджуємо його окремо.
                await TryAcknowledgeCancellationAsync(
                    job.Id,
                    leaseToken);
            }
            else
            {
                _logger.LogInformation(
                    "AI generation job {JobId} completed.",
                    job.Id);
            }
        }

        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested ||
                  jobCancellation.IsCancellationRequested)
        {
            _logger.LogInformation(
                "AI generation job {JobId} interrupted " +
                "because shutdown, cancellation or lease loss.",
                job.Id);

            if (!stoppingToken.IsCancellationRequested)
            {
                await TryAcknowledgeCancellationAsync(
                    job.Id,
                    leaseToken);
            }
        }

        catch (Exception ex)
        {

            _logger.LogError(
                ex,
                "AI GENERATION FAILED. " +
                "JobId={JobId}, " +
                "ExceptionType={ExceptionType}, " +
                "Message={ExceptionMessage}",
                job.Id,
                ex.GetType().FullName,
                ex.Message);


            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var leaseService = scope.ServiceProvider
                .GetRequiredService<
                    IAiGenerationJobLeaseService>();


            var userMessage = ex switch
            {
                NotSupportedException => ex.Message,

                ArgumentException => ex.Message,

                InvalidOperationException
                    when ex.Message.StartsWith(
                        "Не вдалося завантажити навчальний ресурс.",
                        StringComparison.Ordinal)
                    => ex.Message,

                InvalidOperationException
                    when ex.Message.StartsWith(
                        "Навчальний текст",
                        StringComparison.Ordinal)
                    => ex.Message,

                _ => "Не вдалося завершити AI-генерацію."
            };


            // Не зберігаємо повний текст винятку
            // у користувацькому ErrorMessage.
            var failed = await leaseService.FailAsync(
                job.Id,
                leaseToken,
                userMessage);

            if (!failed)
            {
                await TryAcknowledgeCancellationAsync(
                    job.Id,
                    leaseToken);
            }
        }
        finally
        {
            jobCancellation.Cancel();

            try
            {
                await heartbeatTask;
            }
            catch (OperationCanceledException)
            {
                // Нормальне завершення heartbeat.
            }
        }
    }

    private async Task RunHeartbeatAsync(
        Guid jobId,
        Guid leaseToken,
        CancellationTokenSource jobCancellation)
    {
        try
        {
            using var timer = new PeriodicTimer(
                HeartbeatInterval);

            while (await timer.WaitForNextTickAsync(
                jobCancellation.Token))
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var leaseService = scope.ServiceProvider
                    .GetRequiredService<
                        IAiGenerationJobLeaseService>();

                var renewed = await leaseService
                    .RenewLeaseAsync(
                        jobId,
                        leaseToken,
                        jobCancellation.Token);

                if (!renewed)
                {
                    _logger.LogWarning(
                        "AI job {JobId}: lease renewal " +
                        "failed or cancellation requested.",
                        jobId);

                    jobCancellation.Cancel();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
            when (jobCancellation.IsCancellationRequested)
        {
            // Очікуване припинення heartbeat.
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Heartbeat failed for AI job {JobId}.",
                jobId);

            // У разі втрати контролю над lease
            // безпечніше зупинити генерацію.
            jobCancellation.Cancel();
        }
    }

    private async Task TryAcknowledgeCancellationAsync(
        Guid jobId,
        Guid leaseToken)
    {
        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var leaseService = scope.ServiceProvider
                .GetRequiredService<
                    IAiGenerationJobLeaseService>();

            await leaseService.AcknowledgeCancellationAsync(
                jobId,
                leaseToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Could not acknowledge cancellation " +
                "for AI job {JobId}.",
                jobId);
        }
    }
}
