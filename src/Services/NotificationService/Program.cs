using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<CourseCompletedConsumer>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", (IOptions<RabbitMqOptions> options) => Results.Ok(new
{
    status = "healthy",
    service = "notification-service",
    rabbitMq = options.Value.HostName
}));

app.MapGet("/api/notifications/recent", (NotificationStore store) => Results.Ok(store.GetRecent(30)));

app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
