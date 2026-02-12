namespace Shared.Contracts.Events;

public sealed record CourseCompletedEvent(
    Guid EventId,
    DateTime OccurredAtUtc,
    int StudentId,
    int CourseId,
    string CourseTitle,
    int Score,
    bool IsPassed);
