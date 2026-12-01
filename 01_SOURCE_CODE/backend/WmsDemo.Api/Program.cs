using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.IdentityModel.Tokens;
using WmsDemo.Api;
using WmsDemo.Api.Auth;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Repositories;
using WmsDemo.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Listen on 0.0.0.0:${PORT:-5000} by default if ASPNETCORE_URLS is not set externally (Render / Railway / VPS ready)
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    string? cloudPort = Environment.GetEnvironmentVariable("PORT");
    string listenPort = !string.IsNullOrWhiteSpace(cloudPort)
        && int.TryParse(cloudPort, out int parsedPort)
        && parsedPort is > 0 and <= 65535
        ? parsedPort.ToString()
        : "5000";
    builder.WebHost.UseUrls($"http://0.0.0.0:{listenPort}");
}

// Allow large Excel uploads up to 50 MB without HTTP 413
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 52_428_800;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 52_428_800;
});

// Enable Brotli + Gzip response compression (including JSON payloads)
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/json"]);
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Fastest;
});
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
{
    options.Level = CompressionLevel.Fastest;
});

string resolvedConnectionString = CloudDatabaseBootstrap.ResolveConnectionString(builder.Configuration);
builder.Services.AddSingleton<IDbConnectionFactory>(
    new NpgsqlConnectionFactory(resolvedConnectionString));
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<AdminRepository>();
builder.Services.AddScoped<AuditLogRepository>();
builder.Services.AddScoped<SparePartsRepository>();
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddScoped<DuplicateStagingRepository>();
builder.Services.AddScoped<ImportPipelineRepository>();
builder.Services.AddScoped<PendingCodeRepository>();
builder.Services.AddScoped<PendingMinMaxRepository>();
builder.Services.AddScoped<DailyTasksRepository>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("DemoFrontendCors", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var snakeCaseJsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
};

var jwtService = new JwtTokenService(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = JwtTokenService.Issuer,
            ValidateAudience = true,
            ValidAudience = JwtTokenService.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtService.SigningKey,
            ValidateLifetime = true,
            RoleClaimType = "role",
            NameClaimType = "username",
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(
                    new ApiErrorResponse(ErrorCodes.ErrUnauthorized, "Yêu cầu đăng nhập hợp lệ (Bearer JWT)."),
                    snakeCaseJsonOptions));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(
                    new ApiErrorResponse(ErrorCodes.ErrForbiddenRole, "Không đủ quyền thực hiện thao tác này."),
                    snakeCaseJsonOptions));
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

            var payload = new ApiErrorResponse(
                ErrorCodes.ErrValidation,
                "Dữ liệu đầu vào không hợp lệ hoặc thiếu trường bắt buộc.",
                errors);

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(payload);
        };
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Support HTTPS reverse proxies (Render, Railway, Cloudflare, Nginx)
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Optional Cloud Sandbox auto-bootstrap (runs ONLY when WMS_AUTO_INIT_DB=true and DB is brand-new/empty)
await CloudDatabaseBootstrap.EnsureInitializedIfEnabledAsync(
    app.Services.GetRequiredService<IDbConnectionFactory>(),
    app.Logger,
    app.Environment.ContentRootPath);

app.UseCors("DemoFrontendCors");
app.UseResponseCompression();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve built frontend static assets from wwwroot (disable caching for index.html so testers see updates immediately on F5)
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.File.Name.Equals("index.html", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
            ctx.Context.Response.Headers.Pragma = "no-cache";
            ctx.Context.Response.Headers.Expires = "0";
        }
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Only fall back to SPA index.html for non-API routes so missing /api/* endpoints return 404
app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(
            new ApiErrorResponse(ErrorCodes.ErrNotFound, "API endpoint not found."),
            snakeCaseJsonOptions));
        return;
    }

    string indexPath = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
    if (File.Exists(indexPath))
    {
        context.Response.Headers.CacheControl = "no-cache, no-store, must-revalidate";
        context.Response.Headers.Pragma = "no-cache";
        context.Response.Headers.Expires = "0";
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(indexPath);
    }
    else
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsync("WMS V2 (07_DATABASE_UD) Backend .NET 8 đang chạy.");
    }
});

app.Run();
