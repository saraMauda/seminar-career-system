using jobs_service_backend.Data;
using Microsoft.EntityFrameworkCore;
using jobs_service_backend.BLL.Repositories.Repositories; 
using jobs_service_backend.BLL.Repositories.Services;     
using jobs_service_backend.BLL.Services;
using FluentValidation.AspNetCore;
using FluentValidation;
using jobs_service_backend.BLL.Validators;
using jobs_service_backend.Consumers;
using jobs_service_backend.Infrastructure;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

var jobsJwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
if (string.IsNullOrWhiteSpace(jobsJwtSecret))
{
    throw new InvalidOperationException("JWT_SECRET environment variable is required.");
}
var jobsDbConnection = Environment.GetEnvironmentVariable("JOBS_DB_CS");
if (string.IsNullOrWhiteSpace(jobsDbConnection))
{
    throw new InvalidOperationException("JOBS_DB_CS environment variable is required.");
}
var rabbitMqHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
if (string.IsNullOrWhiteSpace(rabbitMqHost))
{
    throw new InvalidOperationException("RABBITMQ_HOST environment variable is required.");
}

builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDevCors", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            // Allow any Vite/Preview port on localhost without maintaining a static port list
            policy
                .SetIsOriginAllowed(static origin =>
                {
                    if (string.IsNullOrEmpty(origin)) return false;
                    try
                    {
                        var uri = new Uri(origin);
                        return uri.Host is "localhost" or "127.0.0.1";
                    }
                    catch
                    {
                        return false;
                    }
                })
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            policy
                .WithOrigins("http://localhost:5173", "http://localhost:5174", "http://127.0.0.1:5173", "http://127.0.0.1:5174")
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(jobsDbConnection));

builder.Services.AddScoped<IJobRepository, JobRepository>();
builder.Services.AddScoped<IInvitationRepository, InvitationRepository>();
builder.Services.AddScoped<IApplicationRepository, ApplicationRepository>();
builder.Services.AddScoped<ITagRepository, TagRepository>();

builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<IInvitationService, InvitationService>();
builder.Services.AddScoped<ITagService, TagService>();
builder.Services.AddScoped<IAdminStatsService, AdminStatsService>();

builder.Services.AddScoped<IIdentityService, IdentityService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IStudentProfileSnapshotReader, StudentProfileSnapshotReader>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IMessageDedupStore, InMemoryMessageDedupStore>();
builder.Services.AddScoped<IReadModelReplayService, JobsReadModelReplayService>();

builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateJobDtoValidator>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        const string issuer = "IdentityService";
        const string audience = "seminar-client";

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jobsJwtSecret)),
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2),
            NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumer<ApplicationSubmittedEventConsumer>();
    x.AddConsumer<StudentProfileSnapshotEventConsumer>();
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

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Jobs Service API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter: Bearer {your JWT token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    using var seedScope = app.Services.CreateScope();
    var dbContext = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
    var seedLogger = seedScope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DevelopmentDataSeeder");
    await DevelopmentDataSeeder.SeedIfNeededAsync(dbContext, seedLogger);
}



app.Use(async (context, next) =>
{
    const string headerName = "X-Correlation-Id";
    var correlationId = context.Request.Headers.TryGetValue(headerName, out var incoming) && !string.IsNullOrWhiteSpace(incoming)
        ? incoming.ToString()
        : Guid.NewGuid().ToString();
    context.Items[headerName] = correlationId;
    context.Response.Headers[headerName] = correlationId;
    using (app.Logger.BeginScope(new Dictionary<string, object?>
    {
        ["ServiceName"] = "JobsService",
        ["CorrelationId"] = correlationId,
        ["ActionName"] = context.Request.Path.Value ?? "unknown"
    }))
    {
        await next();
    }
});

//app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("FrontendDevCors");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    var database = await db.Database.CanConnectAsync(cancellationToken);
    var rabbitmq = true;
    var readModel = await db.StudentProfileSnapshots.AsNoTracking().AnyAsync(cancellationToken);
    var status = (database && rabbitmq && readModel) ? "Healthy" : "Degraded";
    return Results.Json(new { status, database, rabbitmq, readModel });
}).AllowAnonymous();
app.MapControllers();

app.Run();