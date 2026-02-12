var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    name = "study-microservices-gateway",
    description = "Single entry point for all microservices",
    routes = new[]
    {
        "GET /api/courses",
        "POST /api/courses",
        "POST /api/progress",
        "GET /api/progress/{studentId}",
        "GET /api/notifications/recent",
        "GET /notifications/index.html",
        "WS /hubs/notifications"
    }
}));

app.MapReverseProxy();

app.Run();
