internal sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string Exchange { get; set; } = "learning.events";
    public string RoutingKey { get; set; } = "course.completed";
    public string Queue { get; set; } = "notification.course.completed";
}
