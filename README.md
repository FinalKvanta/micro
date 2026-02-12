# Study Microservices (.NET)

Clean .NET microservices project for deployment.

## Services

- `ApiGateway` (`src/Gateway/ApiGateway`) - single entry point (YARP), port `8080`
- `CourseService` (`src/Services/CourseService`) - course catalog API, port `7001`
- `ProgressService` (`src/Services/ProgressService`) - progress API + RabbitMQ publish, port `7002`
- `NotificationService` (`src/Services/NotificationService`) - RabbitMQ consume + SignalR, port `7003`
- `RabbitMQ` - message broker, ports `5672` and UI `15672`

## Run

### Option 1: Docker

```bash
docker compose up --build
```

### Option 2: Local (4 terminals)

```bash
dotnet run --project src/Services/CourseService/CourseService.csproj --launch-profile http
dotnet run --project src/Services/ProgressService/ProgressService.csproj --launch-profile http
dotnet run --project src/Services/NotificationService/NotificationService.csproj --launch-profile http
dotnet run --project src/Gateway/ApiGateway/ApiGateway.csproj --launch-profile http
```

## Quick check

```bash
curl http://localhost:8080/
curl http://localhost:8080/api/courses
curl http://localhost:8080/api/progress/101
```

SignalR demo page:

- `http://localhost:8080/notifications/index.html`

HTTP request examples:

- `demo/requests.http`

## Build

```bash
dotnet build StudyMicroservices.slnx
```
