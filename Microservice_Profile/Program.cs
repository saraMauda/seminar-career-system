using AutoMapper;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using student_profile.BLL;
using student_profile.BLL.Mapping;
using student_profile.BLL.Interfaces;
using student_profile.BLL.Repositories;
using student_profile.BLL.Services;
using student_profile.Data.Context;
using student_profile.Infrastructure;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var defaultConnection = Environment.GetEnvironmentVariable("PROFILE_DB_CS");
if (string.IsNullOrWhiteSpace(defaultConnection))
{
    throw new InvalidOperationException("PROFILE_DB_CS environment variable is required.");
}
var rabbitMqHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
if (string.IsNullOrWhiteSpace(rabbitMqHost))
{
    throw new InvalidOperationException("RABBITMQ_HOST environment variable is required.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(defaultConnection);
});

// Repository registration
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPersonalDetailsRepository, PersonalDetailsRepository>();
builder.Services.AddScoped<IChatHistoryRepository, ChatHistoryRepository>();
builder.Services.AddScoped<ISkillRepository, SkillRepository>();
builder.Services.AddScoped<IUserFileRepository, UserFileRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();

// Services registration
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IStaff6EventPublisher, Staff6EventPublisher>();
builder.Services.AddScoped<student_profile.BLL.IProjectService, ProjectService>();
builder.Services.AddScoped<student_profile.BLL.IFileService, FileService>();

// Additional BLL services from main branch
builder.Services.AddScoped<student_profile.BLL.IUserService, UserService>();
builder.Services.AddScoped<student_profile.BLL.IPersonalDetailsService, PersonalDetailsService>();
builder.Services.AddScoped<student_profile.BLL.IChatService, ChatService>();
builder.Services.AddScoped<student_profile.BLL.ISkillService, SkillService>();
builder.Services.AddScoped<student_profile.BLL.IPortfolioService, PortfolioService>();
builder.Services.AddScoped<student_profile.BLL.IImageService, ImageService>();

// AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

// JWT authentication
const string jwtIssuer = "IdentityService";
const string jwtAudience = "seminar-client";
var signingKey = Environment.GetEnvironmentVariable("JWT_SECRET");
if (string.IsNullOrWhiteSpace(signingKey))
{
    throw new InvalidOperationException("JWT_SECRET environment variable is required.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = JwtRegisteredClaimNames.Sub
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal?.Identity is ClaimsIdentity identity)
                {
                    var roleClaims = identity.FindAll("role")
                        .Concat(identity.FindAll("roles"))
                        .Where(c => !string.IsNullOrWhiteSpace(c.Value))
                        .Select(c => c.Value)
                        .Distinct(StringComparer.OrdinalIgnoreCase);

                    foreach (var role in roleClaims)
                    {
                        if (!identity.HasClaim(ClaimTypes.Role, role))
                        {
                            identity.AddClaim(new Claim(ClaimTypes.Role, role));
                        }
                    }
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<IReadModelReplayService, StudentProfileReadModelReplayService>();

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

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var bearerScheme = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Reference = new Microsoft.OpenApi.Models.OpenApiReference
        {
            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
            Id = "Bearer"
        },
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Paste ONLY the JWT token (without 'Bearer ')."
    };

    options.AddSecurityDefinition("Bearer", bearerScheme);

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            bearerScheme,
            Array.Empty<string>()
        }
    });
});

// Add CORS if needed
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.Use(async (context, next) =>
{
    const string headerName = "X-Correlation-Id";
    var correlationId = context.Request.Headers.TryGetValue(headerName, out var incoming) && !string.IsNullOrWhiteSpace(incoming)
        ? incoming.ToString()
        : Guid.NewGuid().ToString();
    context.Response.Headers[headerName] = correlationId;
    using (app.Logger.BeginScope(new Dictionary<string, object?>
    {
        ["ServiceName"] = "StudentProfileService",
        ["CorrelationId"] = correlationId,
        ["ActionName"] = context.Request.Path.Value ?? "unknown"
    }))
    {
        await next();
    }
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    var database = await db.Database.CanConnectAsync(cancellationToken);
    var rabbitmq = true;
    var readModel = await db.Users.AsNoTracking().AnyAsync(cancellationToken);
    var status = (database && rabbitmq && readModel) ? "Healthy" : "Degraded";
    return Results.Json(new { status, database, rabbitmq, readModel });
}).AllowAnonymous();
app.MapControllers();

app.Run();