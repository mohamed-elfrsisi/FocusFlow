using System.Globalization;
using System.Threading.RateLimiting;
using FocusFlow.BLL.Services.Implementations.Ai;
using FocusFlow.PL.Endpoints;
using FocusFlow.PL.Localization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Logging
// ---------------------------------------------------------------------------
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(context.HostingEnvironment.ContentRootPath, "logs", "focusflow-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7));

// ---------------------------------------------------------------------------
// Data Protection
// Keys are persisted to disk so that OAuth state/correlation cookies and auth
// cookies survive app pool recycles and restarts on IIS. Without this you get
// "Correlation failed" / "The oauth state was missing or invalid" in production.
// IMPORTANT: do NOT delete App_Data when re-deploying.
// ---------------------------------------------------------------------------
var keysPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
Directory.CreateDirectory(keysPath);
builder.Services.AddDataProtection()
    .SetApplicationName("FocusFlow")
    .PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// ---------------------------------------------------------------------------
// Forwarded headers (IIS / reverse proxy)
// Makes Request.Scheme = https and the correct client IP, so the OAuth
// redirect_uri is generated as https://your-site.runasp.net/... and not http://
// ---------------------------------------------------------------------------
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// ---------------------------------------------------------------------------
// Application services
// ---------------------------------------------------------------------------
builder.Services.AddBusinessLayer(builder.Configuration, builder.Environment, builder.Environment.ContentRootPath);
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();
builder.Services.AddSingleton<ICommunityNotifier, SignalRCommunityNotifier>();

builder.Services.AddFocusFlowAuthentication(builder.Environment);

builder.Services.AddAuthorization(options => options.AddFocusFlowPolicies());
builder.Services.Configure<AudienceOptions>(builder.Configuration.GetSection("Audience"));
builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.AddHttpClient<IGeoIpService, IpWhoIsGeoIpService>();
builder.Services.AddHttpClient<IAiService, AiService>();
builder.Services.AddSingleton<IPageVisitQueue, PageVisitQueue>();
builder.Services.AddHostedService<PageVisitWriter>();
builder.Services.AddScoped<IAuthEventLogger, AuthEventLogger>();

builder.Services.AddSignalR().AddJsonProtocol(options =>
{
    options.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.PayloadSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    options.PayloadSerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
});

builder.Services.AddRazorPages();
builder.Services.AddLocalization();
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var english = new CultureInfo("en");
    var arabic = new CultureInfo("ar");
    options.DefaultRequestCulture = new RequestCulture(english);
    options.SupportedCultures = new[] { english, arabic };
    options.SupportedUICultures = new[] { english, arabic };
    options.RequestCultureProviders.Insert(0, new FfCookieRequestCultureProvider());
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var details = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors.Select(error =>
                        ServerMessages.Localize(string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Invalid value." : error.ErrorMessage)).ToArray());
            return new BadRequestObjectResult(new
            {
                error = "validation_error",
                message = ServerMessages.Localize("Please check the submitted values."),
                details
            });
        };
    });

// ---------------------------------------------------------------------------
// CORS - App:BaseUrl MUST be your real https site URL in production
// ---------------------------------------------------------------------------
var appOrigin = builder.Configuration["App:BaseUrl"] ?? "http://localhost:5080";
if (Uri.TryCreate(appOrigin, UriKind.Absolute, out var appUri))
{
    appOrigin = appUri.GetLeftPart(UriPartial.Authority);
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("App", policy => policy
        .WithOrigins(appOrigin)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// ---------------------------------------------------------------------------
// Rate limiting
// ---------------------------------------------------------------------------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = "rate_limited",
            message = "Too many attempts. Please wait a moment and try again."
        }, cancellationToken);
    };
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("admin", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 25 * 1024 * 1024;
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// Pipeline
// ---------------------------------------------------------------------------

// Must be FIRST so everything after it sees the real scheme (https) and client IP.
app.UseForwardedHeaders();

app.UseSerilogRequestLogging();
app.UseResponseCompression();
// Request localization must run before the exception middleware so that error
// responses are produced with the right culture, and before anything that
// renders text (pages, the /api/i18n endpoint, server messages).
app.UseRequestLocalization();
app.UseMiddleware<RequestMetricsMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(self), microphone=(self), display-capture=(self), geolocation=()";
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self' https://cdn.jsdelivr.net; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: blob:; font-src 'self' data:; connect-src 'self' ws: wss:; " +
        "object-src 'none'; base-uri 'self'; frame-ancestors 'none'";
    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseCors("App");
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<UserAccessMiddleware>();
app.UseAuthorization();
app.UseMiddleware<AudienceTrackingMiddleware>();

app.MapRazorPages();
app.MapControllers();
app.MapI18nEndpoints();

// Old static entry points keep working and land on the Razor pages.
app.MapGet("/login.html", (HttpContext context) => Results.Redirect("/login" + context.Request.QueryString));
app.MapGet("/signup.html", (HttpContext context) => Results.Redirect("/register" + context.Request.QueryString));
app.MapGet("/admin.html", (HttpContext context) => Results.Redirect("/admin" + context.Request.QueryString));
app.MapGet("/forgot-password.html", (HttpContext context) => Results.Redirect("/forgot-password" + context.Request.QueryString));
app.MapGet("/reset-password.html", (HttpContext context) => Results.Redirect("/reset-password" + context.Request.QueryString));
app.MapGet("/verify.html", (HttpContext context) => Results.Redirect("/verify" + context.Request.QueryString));
foreach (var (legacy, route) in new[]
{
    ("/index.html", "/"), ("/dashboard.html", "/dashboard"), ("/tasks.html", "/tasks"), ("/focus.html", "/focus"),
    ("/teams.html", "/teams"), ("/team-room.html", "/team-room"), ("/session-room.html", "/session-room"),
    ("/library.html", "/library"), ("/profile.html", "/profile")
})
{
    app.MapGet(legacy, (HttpContext context) => Results.Redirect(route + context.Request.QueryString));
}

app.MapGet("/oauth-callback.html", (HttpContext context) => Results.Redirect("/oauth-callback" + context.Request.QueryString));

app.MapGet("/health", async (IUnitOfWork uow, CancellationToken cancellationToken) =>
{
    try
    {
        await uow.Users.CountAsync(_ => true, cancellationToken);
        return Results.Ok(new
        {
            status = "Healthy",
            application = "responding",
            database = "reachable",
            checkedAtUtc = DateTime.UtcNow
        });
    }
    catch (System.Exception ex)
    {
        return Results.Json(new
        {
            status = "Unhealthy",
            application = "responding",
            database = "unreachable",
            detail = ex.GetType().Name,
            checkedAtUtc = DateTime.UtcNow
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapHub<TeamHub>("/hubs/team");
app.MapHub<SessionHub>("/hubs/session");
app.MapHub<CommunityHub>("/hubs/community");

// A seeding failure (e.g. database unreachable) must not crash the whole site
// with HTTP 500.30; log it and keep the app running so /health and logs work.
try
{
    await AdminSeeder.SeedAsync(app.Services);
}
catch (System.Exception ex)
{
    app.Logger.LogError(ex, "Admin seeding failed. The app will continue to start.");
}

app.Run();

public partial class Program
{
}