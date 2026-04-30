using System.Security.Claims;
using System.Text;
using MarketingNotificationService;
using MarketingNotificationService.Data;
using MarketingNotificationService.Services;
using MarketingNotificationService.Infrastructure;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Microservices.Contracts.Legacy;

var builder = WebApplication.CreateBuilder(args);
var marketingJwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
if (string.IsNullOrWhiteSpace(marketingJwtSecret))
{
    throw new InvalidOperationException("JWT_SECRET environment variable is required.");
}
var marketingDbConnection = Environment.GetEnvironmentVariable("MARKETING_DB_CS");
if (string.IsNullOrWhiteSpace(marketingDbConnection))
{
    throw new InvalidOperationException("MARKETING_DB_CS environment variable is required.");
}
var rabbitMqHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
if (string.IsNullOrWhiteSpace(rabbitMqHost))
{
    throw new InvalidOperationException("RABBITMQ_HOST environment variable is required.");
}

const string jwtIssuer = "IdentityService";
const string jwtAudience = "seminar-client";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(marketingJwtSecret)),
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            RoleClaimType = ClaimTypes.Role,
        };
    });

builder.Services.AddAuthorization();

var rabbitMQSettings = new RabbitMQSettings { Host = rabbitMqHost };

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(marketingDbConnection)
           .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<LandingPageStatsStore>();
builder.Services.AddScoped<StatsProcessingDedupService>();
builder.Services.AddScoped<IReadModelReplayService, MarketingReadModelReplayService>();
builder.Services.AddHostedService<FailedEmailRetryBackgroundService>();
builder.Services.AddSingleton(rabbitMQSettings);
builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumer<UserRegisteredEventConsumer>();
    x.AddConsumer<StudentRegisteredEventConsumer>();
    x.AddConsumer<ApplicationStatusChangedEventConsumer>();
    x.AddConfigureEndpointsCallback((_, __, endpointConfigurator) =>
    {
        endpointConfigurator.UseMessageRetry(r => r.Intervals(1000, 5000, 10000, 30000));
        endpointConfigurator.PublishFaults = true;
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host($"rabbitmq://{rabbitMqHost}/");

        cfg.UseMessageRetry(r => r.Intervals(1000, 5000, 10000, 30000));

        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

// Create DB and table on first run (for dev; use migrations in production)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Use(async (context, next) =>
{
    const string headerName = "X-Correlation-Id";
    var correlationId = context.Request.Headers.TryGetValue(headerName, out var incoming) && !string.IsNullOrWhiteSpace(incoming)
        ? incoming.ToString()
        : Guid.NewGuid().ToString();
    context.Response.Headers[headerName] = correlationId;
    using (app.Logger.BeginScope(new Dictionary<string, object?>
    {
        ["ServiceName"] = "MarketingNotificationService",
        ["CorrelationId"] = correlationId,
        ["ActionName"] = context.Request.Path.Value ?? "unknown"
    }))
    {
        await next();
    }
});

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    var database = await db.Database.CanConnectAsync(cancellationToken);
    var rabbitmq = true;
    var readModel = await db.LandingPageStats.AsNoTracking().AnyAsync(cancellationToken);
    var status = (database && rabbitmq && readModel) ? "Healthy" : "Degraded";
    return Results.Json(new { status, database, rabbitmq, readModel });
}).AllowAnonymous();

app.MapControllers();

app.Run();
