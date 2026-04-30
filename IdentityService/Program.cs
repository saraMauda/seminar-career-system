using IdentityService.Data;
using IdentityService.Security;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var jwtSecretEnv = Environment.GetEnvironmentVariable("JWT_SECRET");
if (string.IsNullOrWhiteSpace(jwtSecretEnv))
{
    throw new InvalidOperationException("JWT_SECRET environment variable is required.");
}
var identityDbConnection = Environment.GetEnvironmentVariable("IDENTITY_DB_CS");
if (string.IsNullOrWhiteSpace(identityDbConnection))
{
    throw new InvalidOperationException("IDENTITY_DB_CS environment variable is required.");
}
var rabbitMqHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
if (string.IsNullOrWhiteSpace(rabbitMqHost))
{
    throw new InvalidOperationException("RABBITMQ_HOST environment variable is required.");
}

const string expectedJwtIssuer = "IdentityService";
const string expectedJwtAudience = "seminar-client";
var devClientOrigins = new[]
{
    "http://localhost:5173",
    "https://localhost:5173",
    "http://localhost:5174",
    "https://localhost:5174",
    "http://127.0.0.1:5173",
    "https://127.0.0.1:5173",
    "http://127.0.0.1:5174",
    "https://127.0.0.1:5174",
};

// Add services to the container.
builder.Services.AddDbContext<IdentityContext>(options =>
    options.UseSqlServer(identityDbConnection));

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddCors(options =>
{
    options.AddPolicy("SeminarClientDev", policy =>
    {
        policy
            .WithOrigins(devClientOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .ValidateDataAnnotations();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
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

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var keyBytes = Encoding.UTF8.GetBytes(jwtSecretEnv);
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidateIssuer = true,
            ValidIssuer = expectedJwtIssuer,
            ValidateAudience = true,
            ValidAudience = expectedJwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = JwtRegisteredClaimNames.Sub,
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<TokenService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();
app.UseCors("SeminarClientDev");
app.Use(async (context, next) =>
{
    const string headerName = "X-Correlation-Id";
    var correlationId = context.Request.Headers.TryGetValue(headerName, out var incoming) && !string.IsNullOrWhiteSpace(incoming)
        ? incoming.ToString()
        : Guid.NewGuid().ToString();
    context.Response.Headers[headerName] = correlationId;
    using (app.Logger.BeginScope(new Dictionary<string, object?>
    {
        ["ServiceName"] = "IdentityService",
        ["CorrelationId"] = correlationId,
        ["ActionName"] = context.Request.Path.Value ?? "unknown"
    }))
    {
        await next();
    }
});

app.UseAuthentication();

app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
