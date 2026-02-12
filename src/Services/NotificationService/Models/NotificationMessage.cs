using Shared.Contracts.Events;

internal sealed record NotificationMessage(
    Guid EventId,
    int StudentId,
    int CourseId,
    string CourseTitle,
    int Score,
    bool IsPassed,
    DateTime OccurredAtUtc,
    string Message)
{
    public static NotificationMessage FromEvent(CourseCompletedEvent @event)
    {
        var message = @event.IsPassed
            ? $"Student {@event.StudentId} passed '{@event.CourseTitle}' with score {@event.Score}."
            : $"Student {@event.StudentId} did not pass '{@event.CourseTitle}'. Score: {@event.Score}.";

        return new NotificationMessage(
            @event.EventId,
            @event.StudentId,
            @event.CourseId,
            @event.CourseTitle,
            @event.Score,
            @event.IsPassed,
            @event.OccurredAtUtc,
            message);
    }
}
