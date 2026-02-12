using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Shared.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
builder.Services.AddSingleton<ProgressRepository>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "progress-service",
    status = "ok",
    endpoints = new[]
    {
        "POST /api/progress",
        "GET /api/progress/{studentId}"
    }
}));

app.MapGet("/health", (IOptions<RabbitMqOptions> options) => Results.Ok(new
{
    status = "healthy",
    service = "progress-service",
    rabbitMq = options.Value.HostName
}));

app.MapPost("/api/progress", async (
    SubmitProgressRequest request,
    ProgressRepository repository,
    IEventPublisher publisher,
    CancellationToken cancellationToken) =>
{
    if (request.StudentId <= 0)
    {
        return Results.BadRequest(new { message = "StudentId must be greater than 0." });
    }

    if (request.CourseId <= 0)
    {
        return Results.BadRequest(new { message = "CourseId must be greater than 0." });
    }

    if (string.IsNullOrWhiteSpace(request.CourseTitle))
    {
        return Results.BadRequest(new { message = "CourseTitle is required." });
    }

    if (request.Score is < 0 or > 100)
    {
        return Results.BadRequest(new { message = "Score must be between 0 and 100." });
    }

    var progress = repository.Add(request);

    var courseCompletedEvent = new CourseCompletedEvent(
        EventId: Guid.NewGuid(),
        OccurredAtUtc: progress.CompletedAtUtc,
        StudentId: progress.StudentId,
        CourseId: progress.CourseId,
        CourseTitle: progress.CourseTitle,
        Score: progress.Score,
        IsPassed: progress.IsPassed);

    await publisher.PublishCourseCompletedAsync(courseCompletedEvent, cancellationToken);

    return Results.Created($"/api/progress/{progress.StudentId}", progress);
});

app.MapGet("/api/progress/{studentId:int}", (int studentId, ProgressRepository repository) =>
{
    var progress = repository.GetByStudent(studentId);
    return Results.Ok(progress);
});

app.Run();

internal sealed class ProgressRepository
{
    private readonly ConcurrentDictionary<int, List<LearningProgress>> _studentProgress = new();

    public LearningProgress Add(SubmitProgressRequest request)
    {
        var progress = new LearningProgress(
            request.StudentId,
            request.CourseId,
            request.CourseTitle.Trim(),
            request.Score,
            DateTime.UtcNow,
            request.Score >= 60);

        var records = _studentProgress.GetOrAdd(request.StudentId, _ => new List<LearningProgress>());

        lock (records)
        {
            records.Add(progress);
        }

        return progress;
    }

    public IReadOnlyCollection<LearningProgress> GetByStudent(int studentId)
    {
        if (!_studentProgress.TryGetValue(studentId, out var records))
        {
            return Array.Empty<LearningProgress>();
        }

        lock (records)
        {
            return records
                .OrderByDescending(p => p.CompletedAtUtc)
                .ToArray();
        }
    }
}

internal sealed record SubmitProgressRequest(
    int StudentId,
    int CourseId,
    string CourseTitle,
    int Score);

internal sealed record LearningProgress(
    int StudentId,
    int CourseId,
    string CourseTitle,
    int Score,
    DateTime CompletedAtUtc,
    bool IsPassed);
