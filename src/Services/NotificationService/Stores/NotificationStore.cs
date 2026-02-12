using System.Collections.Concurrent;

internal sealed class NotificationStore
{
    private const int MaxItems = 100;
    private readonly ConcurrentQueue<NotificationMessage> _items = new();

    public void Add(NotificationMessage item)
    {
        _items.Enqueue(item);

        while (_items.Count > MaxItems)
        {
            _items.TryDequeue(out _);
        }
    }

    public IReadOnlyCollection<NotificationMessage> GetRecent(int take)
    {
        return _items
            .Reverse()
            .Take(take)
            .ToArray();
    }
}
