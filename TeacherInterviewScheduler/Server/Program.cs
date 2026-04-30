using AutoMapper;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;
using SchedulingService.BLL.Repositories;
using SchedulingService.BLL.Services;
using SchedulingService.Data;
using SchedulingService.Consumers;
using SchedulingService.Infrastructure;
using SchedulingService.Mapping;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var rabbitMqHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
if (string.IsNullOrWhiteSpace(rabbitMqHost))
{
    throw new InvalidOperationException("RABBITMQ_HOST environment variable is required.");
}

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new InvalidOperationException("JWT_SECRET environment variable is required.");
}

const string jwtIssuer = "IdentityService";
const string jwtAudience = "seminar-client";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = JwtRegisteredClaimNames.Sub
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumer<InterviewScheduledEventConsumer>();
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

builder.Services.AddDbContext<SchedulingDbContext>(options =>
{
    var cs = Environment.GetEnvironmentVariable("SCHEDULING_DB_CS");
    if (string.IsNullOrWhiteSpace(cs))
        throw new InvalidOperationException("The SCHEDULING_DB_CS environment variable is not set.");

    options.UseSqlServer(cs);
});

builder.Services.AddScoped<StudentAvailabilityRepository>();
builder.Services.AddScoped<StudentAvailabilityService>();
builder.Services.AddScoped<ScheduledInterviewsRepository>();
builder.Services.AddScoped<InterviewSlotsRepository>();
builder.Services.AddScoped<InterviewSlotService>();
builder.Services.AddScoped<ScheduleInterviewsService>();
builder.Services.AddScoped<IJobProjectionQuery, JobProjectionQuery>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IMessageDedupStore, InMemoryMessageDedupStore>();
builder.Services.AddScoped<IReadModelReplayService, SchedulingReadModelReplayService>();

builder.Services.AddSingleton<IMapper>(_ =>
{
    var config = new MapperConfiguration(
        cfg =>
        {
            cfg.AddProfile<StudentAvailabilityProfile>();
            cfg.AddProfile<SchedulingService.BLL.Mapping.InterviewSlotsDtoProfile>();

            cfg.AddProfile<InterviewSlotProfile>();
            cfg.AddProfile<ScheduledInterviewProfile>();
        },
        NullLoggerFactory.Instance);
    return config.CreateMapper();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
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
        ["ServiceName"] = "SchedulingService",
        ["CorrelationId"] = correlationId,
        ["ActionName"] = context.Request.Path.Value ?? "unknown"
    }))
    {
        await next();
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (SchedulingDbContext db, IJobProjectionQuery jobsProjection, CancellationToken cancellationToken) =>
{
    var dbReachable = false;
    var jobProjectionsTableOk = false;
    var jobsProjectionSynced = false;

    try
    {
        dbReachable = await db.Database.CanConnectAsync(cancellationToken);
        if (dbReachable)
        {
            await db.JobProjections.AsNoTracking().CountAsync(cancellationToken);
            jobProjectionsTableOk = true;
        }
    }
    catch
    {
        dbReachable = false;
        jobProjectionsTableOk = false;
    }

    try
    {
        jobsProjectionSynced = await jobsProjection.HasAnyJobAsync(cancellationToken);
    }
    catch
    {
        jobsProjectionSynced = false;
    }

    var rabbitmq = true;
    var dependenciesOk = dbReachable && jobProjectionsTableOk && rabbitmq;
    var fullySynced = dependenciesOk && jobsProjectionSynced;
    return Results.Json(
        new
        {
            status = fullySynced ? "Healthy" : dependenciesOk ? "Degraded" : "Unhealthy",
            database = dbReachable,
            jobProjectionsTable = jobProjectionsTableOk,
            rabbitmq,
            readModel = jobsProjectionSynced
        },
        statusCode: dependenciesOk ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.MapControllers();

app.Run();
