using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Anthropic;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RecipeVault.API.Controllers;
using RecipeVault.API.Middleware;
using RecipeVault.Application.Interfaces;
using RecipeVault.Application.Mappings;
using RecipeVault.Application.Services;
using RecipeVault.Core.Interfaces;
using RecipeVault.Infrastructure.Data;
using RecipeVault.Infrastructure.Repositories;
using RecipeVault.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// ── PORT binding for Railway ───────────────────────────────────────────────
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://+:{port}");

// ── Firebase Admin SDK ─────────────────────────────────────────────────────
var firebaseJson = Environment.GetEnvironmentVariable("FIREBASE_SERVICE_ACCOUNT");
var firebaseFilePath = builder.Configuration["Firebase:ServiceAccountPath"];
var firebaseProjectId = builder.Configuration["Firebase:ProjectId"];

GoogleCredential firebaseCredential;
if (!string.IsNullOrEmpty(firebaseJson))
    firebaseCredential = GoogleCredential.FromJson(firebaseJson);
else if (!string.IsNullOrEmpty(firebaseFilePath) && File.Exists(firebaseFilePath))
    firebaseCredential = GoogleCredential.FromFile(firebaseFilePath);
else
    firebaseCredential = GoogleCredential.GetApplicationDefault();

FirebaseApp.Create(new AppOptions
{
    Credential = firebaseCredential,
    ProjectId = firebaseProjectId
});

// ── JWT Authentication ─────────────────────────────────────────────────────
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is not configured");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// ── CORS ───────────────────────────────────────────────────────────────────
var allowedOrigins = new List<string> { "http://localhost:4200" };
var railwayOrigin = Environment.GetEnvironmentVariable("CORS_ALLOWED_ORIGIN")
    ?? builder.Configuration["Cors:AllowedOrigin"];
if (!string.IsNullOrEmpty(railwayOrigin))
    allowedOrigins.Add(railwayOrigin);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
        policy.WithOrigins([.. allowedOrigins])
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// ── Controllers & Swagger ──────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ── Database ───────────────────────────────────────────────────────────────
var dbHost = Environment.GetEnvironmentVariable("DB_HOST");
var dbPort = Environment.GetEnvironmentVariable("DB_PORT") ?? "5432";
var dbName = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "railway";
var dbUser = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres";
var dbPassword = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD");
string connectionString;
if (!string.IsNullOrEmpty(dbHost) && !string.IsNullOrEmpty(dbPassword))
    connectionString = $"Host={dbHost};Port={dbPort};Database={dbName};Username={dbUser};Password={dbPassword};SSL Mode=Disable";
else
    connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// ── HttpClient for reCAPTCHA ───────────────────────────────────────────────
builder.Services.AddHttpClient("recaptcha");

// ── AutoMapper ─────────────────────────────────────────────────────────────
builder.Services.AddAutoMapper(typeof(AutoMapperProfile));

// ── Application Services ───────────────────────────────────────────────────
builder.Services.AddScoped<IRecipeRepository, RecipeRepository>();
builder.Services.AddScoped<IRecipeService, RecipeService>();

builder.Services.AddScoped<ITagRepository, TagRepository>();
builder.Services.AddScoped<ITagService, TagService>();

builder.Services.AddScoped<IMealPlanRepository, MealPlanRepository>();
builder.Services.AddScoped<IMealPlanService, MealPlanService>();

builder.Services.AddScoped<SeedDataService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtService, JwtService>();

// ── AI recipe import (Claude) ──────────────────────────────────────────────
// Key comes from Anthropic:ApiKey, or the ANTHROPIC_API_KEY environment variable when that is empty.
// Retries are off so one click never pays for more than one call.
var anthropicKey = builder.Configuration["Anthropic:ApiKey"];
builder.Services.AddSingleton<IAnthropicClient>(_ => string.IsNullOrWhiteSpace(anthropicKey)
    ? new AnthropicClient { MaxRetries = 0, Timeout = TimeSpan.FromSeconds(60) }
    : new AnthropicClient { ApiKey = anthropicKey, MaxRetries = 0, Timeout = TimeSpan.FromSeconds(60) });
builder.Services.AddScoped<IRecipeParserService, ClaudeRecipeParserService>();

// Counts are in memory, so they reset on redeploy. The per-user limit is checked first
// so a blocked user can't use up the allowance everyone shares.
var importsPerUserPerHour = builder.Configuration.GetValue("Anthropic:ImportsPerUserPerHour", 10);
var importsPerDay = builder.Configuration.GetValue("Anthropic:ImportsPerDay", 50);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
        LimitAiRequests(GetUserKey, importsPerUserPerHour, TimeSpan.FromHours(1)),
        LimitAiRequests(_ => "all-users", importsPerDay, TimeSpan.FromDays(1)));
});

static string GetUserKey(HttpContext context) =>
    context.User.FindFirst("sub")?.Value
    ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
    ?? "anonymous";

// Matches the controller, not the URL: a URL check would also count requests that never pass login
// (such as GET /api/ai/parse-recipe), letting anyone use up the shared allowance.
static bool IsAiAction(HttpContext context) =>
    context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerTypeInfo == typeof(AiController);

static PartitionedRateLimiter<HttpContext> LimitAiRequests(
    Func<HttpContext, string> getKey, int limit, TimeSpan window) =>
    PartitionedRateLimiter.Create<HttpContext, string>(context =>
        IsAiAction(context)
            ? RateLimitPartition.GetFixedWindowLimiter(getKey(context),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = window })
            : RateLimitPartition.GetNoLimiter("not-ai"));

// ── Build ──────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Auto-migrate on startup ────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseCors("AllowAngular");
app.UseMiddleware<CookieJwtMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();
