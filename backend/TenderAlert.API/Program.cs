using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using TenderAlert.API.Auth;
using TenderAlert.Application.Interfaces;
using TenderAlert.Application.Services;
using TenderAlert.Infrastructure.Background;
using TenderAlert.Infrastructure.External;
using TenderAlert.Infrastructure.Health;
using TenderAlert.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ---------- Secrets / config validation ----------
// Secrets are NEVER committed: dev uses `dotnet user-secrets`, prod uses env vars
// (Anthropic__ApiKey, Evolution__ApiKey, ConnectionStrings__Default).
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:Default not configured. Set via user-secrets (dev) or env var ConnectionStrings__Default (prod).");

if (string.IsNullOrWhiteSpace(builder.Configuration["Anthropic:ApiKey"]))
    Console.WriteLine("WARNING: Anthropic:ApiKey not set — AI matching disabled until configured.");
if (string.IsNullOrWhiteSpace(builder.Configuration["Evolution:ApiKey"]))
    Console.WriteLine("WARNING: Evolution:ApiKey not set — WhatsApp alerts disabled until configured.");
if (string.IsNullOrWhiteSpace(builder.Configuration["Paystack:SecretKey"]))
    Console.WriteLine("WARNING: Paystack:SecretKey not set — billing disabled until configured.");

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Jwt:Key not configured or too short (need >=32 chars). Set via user-secrets (dev) or env var Jwt__Key (prod).");

// ---------- Persistence ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

// ---------- External clients ----------
builder.Services.AddHttpClient<IEtendersClient, EtendersClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Etenders:BaseUrl"] ?? "https://ocds-api.etenders.gov.za/");
    client.Timeout = TimeSpan.FromSeconds(120);
});

builder.Services.AddSingleton<ILlmBudget, InMemoryLlmBudget>();
builder.Services.AddHttpClient<IMatchingService, ClaudeMatchingService>(client =>
{
    client.BaseAddress = new Uri("https://api.anthropic.com/");
    client.DefaultRequestHeaders.Add("x-api-key", builder.Configuration["Anthropic:ApiKey"]);
    client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddHttpClient<IBidDraftService, ClaudeBidDraftService>(client =>
{
    client.BaseAddress = new Uri("https://api.anthropic.com/");
    client.DefaultRequestHeaders.Add("x-api-key", builder.Configuration["Anthropic:ApiKey"]);
    client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
    client.Timeout = TimeSpan.FromSeconds(120);
});

builder.Services.AddHttpClient<IWhatsAppService, EvolutionWhatsAppService>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Evolution:BaseUrl"] ?? "http://localhost:8080/");
    client.DefaultRequestHeaders.Add("apikey", builder.Configuration["Evolution:ApiKey"]);
});

builder.Services.AddHttpClient<IPaystackService, PaystackService>(client =>
{
    client.BaseAddress = new Uri("https://api.paystack.co/");
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {builder.Configuration["Paystack:SecretKey"]}");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// ---------- Application services ----------
builder.Services.AddScoped<TenderSyncOrchestrator>();
builder.Services.AddScoped<MatchingOrchestrator>();
builder.Services.AddScoped<WhatsAppInboundService>();
builder.Services.AddScoped<BillingService>();

// ---------- Auth ----------
builder.Services.AddSingleton<JwtTokenService>();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// ---------- Background sync ----------
builder.Services.AddHostedService<TenderSyncBackgroundService>();

// ---------- Health checks ----------
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database", tags: new[] { "ready" })
    .AddCheck<SyncFreshnessHealthCheck>("sync", tags: new[] { "ready" })
    .AddCheck<LlmBudgetHealthCheck>("llm-budget", tags: new[] { "ready" });

// ---------- Rate limiting ----------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Global per-IP cap on everything not explicitly opted out.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var key = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 100,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    // Tighter window for auth endpoints (brute-force / signup abuse).
    options.AddFixedWindowLimiter("auth", o =>
    {
        o.PermitLimit = 10;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });
});

// ---------- Request logging ----------
builder.Services.AddHttpLogging(o =>
    o.LoggingFields = HttpLoggingFields.RequestMethod
        | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode
        | HttpLoggingFields.Duration);

// ---------- API plumbing ----------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT from /api/auth/login (no 'Bearer ' prefix).",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    c.AddSecurityDefinition("Bearer", scheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? new[] { "http://localhost:5173" })
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

// Apply EF Core migrations on startup (schema versioned via Persistence/Migrations).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpLogging();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ---------- Health endpoints ----------
// Liveness: process is up (no dependency checks).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
    .DisableRateLimiting();

// Readiness: dependencies (DB, sync freshness, LLM budget) with JSON detail.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                data = e.Value.Data,
            })
        };
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}).DisableRateLimiting();

app.Run();
