using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<CourseRepository>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "course-service",
    status = "ok",
    endpoints = new[]
    {
        "GET /api/courses",
        "GET /api/courses/{id}",
        "POST /api/courses"
    }
}));

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "course-service" }));

app.MapGet("/api/courses", (CourseRepository repository) => Results.Ok(repository.GetAll()));

app.MapGet("/api/courses/{id:int}", (int id, CourseRepository repository) =>
    repository.TryGetById(id, out var course)
        ? Results.Ok(course)
        : Results.NotFound(new { message = $"Course with id={id} was not found." }));

app.MapPost("/api/courses", (CreateCourseRequest request, CourseRepository repository) =>
{
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest(new { message = "Title is required." });
    }

    if (string.IsNullOrWhiteSpace(request.Category))
    {
        return Results.BadRequest(new { message = "Category is required." });
    }

    if (request.DurationHours <= 0)
    {
        return Results.BadRequest(new { message = "DurationHours must be greater than zero." });
    }

    var course = repository.Add(request);
    return Results.Created($"/api/courses/{course.Id}", course);
});

app.Run();

internal sealed class CourseRepository
{
    private readonly ConcurrentDictionary<int, Course> _courses;
    private int _nextId = 3;

    public CourseRepository()
    {
        _courses = new ConcurrentDictionary<int, Course>(new[]
        {
            KeyValuePair.Create(1, new Course(1, "Client-Server Architecture", "Architecture", "Basics of request-response model and API design", 2)),
            KeyValuePair.Create(2, new Course(2, "Microservice Design Principles", "Microservices", "Bounded context, decomposition, and independent deployment", 2)),
            KeyValuePair.Create(3, new Course(3, "Interservice Communication", "Integration", "REST, events, message brokers, and resilience patterns", 4))
        });
    }

    public IReadOnlyCollection<Course> GetAll() => _courses.Values.OrderBy(c => c.Id).ToArray();

    public bool TryGetById(int id, out Course? course) => _courses.TryGetValue(id, out course);

    public Course Add(CreateCourseRequest request)
    {
        var id = Interlocked.Increment(ref _nextId);

        var course = new Course(
            id,
            request.Title.Trim(),
            request.Category.Trim(),
            request.Description?.Trim() ?? string.Empty,
            request.DurationHours);

        _courses.TryAdd(id, course);
        return course;
    }
}

internal sealed record Course(
    int Id,
    string Title,
    string Category,
    string Description,
    int DurationHours);

internal sealed record CreateCourseRequest(
    string Title,
    string Category,
    string Description,
    int DurationHours);
