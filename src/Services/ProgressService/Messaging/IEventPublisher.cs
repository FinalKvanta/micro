using Shared.Contracts.Events;

internal interface IEventPublisher
{
    Task PublishCourseCompletedAsync(CourseCompletedEvent @event, CancellationToken cancellationToken);
}
