using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Endpoints;
using OnlineStore.Api.Infrastructure;
using OnlineStore.Api.Persistence;
using OnlineStore.Api.Returns;
using OnlineStore.Domain.Application;
using OnlineStore.Domain.Notifications;

var builder = WebApplication.CreateBuilder(args);

// ---------- OpenAPI і формат помилок ----------
builder.Services.AddOpenApi();        // генерує опис API (OpenAPI document)
builder.Services.AddProblemDetails(); // помилки у стандартному форматі application/problem+json
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>(); // зламаний JSON у запиті -> 400, а не 500

// ---------- Dependency Injection ----------
// Сервіси з лабораторної №10: залежності OrderApplicationService (INotificationService, ILogger<T>) підставляє контейнер
builder.Services.AddSingleton<INotificationService, ConsoleNotificationService>();
builder.Services.AddTransient<OrderApplicationService>();
builder.Services.AddScoped<ReturnApplicationService>();   // заявки на повернення (мініпроєкт); залежить від DbContext, тому Scoped

// ---------- База даних: EF Core + SQLite ----------
// AddDbContext реєструє контекст як Scoped (один на HTTP-запит); рядок підключення беремо з appsettings.json
builder.Services.AddDbContext<OnlineStoreDbContext>(options =>
    options.UseSqlite(ConnectionStringResolver.ResolveSqlite(
        builder.Configuration.GetConnectionString("Default"),
        builder.Environment.ContentRootPath)));

var app = builder.Build();

await app.InitializeDatabaseAsync();   // міграції + початкові дані (EF Core tools цей код не виконують)

app.UseExceptionHandler();   // необроблений виняток -> 500 у форматі ProblemDetails, без стека викликів
app.UseStatusCodePages();    // порожні відповіді 404/405 теж стають ProblemDetails

if (app.Environment.IsDevelopment())
    app.MapOpenApi();        // документ OpenAPI: /openapi/v1.json

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithName("Health")
    .WithSummary("Перевірка, що API працює");
app.MapOrderEndpoints();
app.MapReferenceEndpoints();
app.MapReturnEndpoints();

app.Run();
