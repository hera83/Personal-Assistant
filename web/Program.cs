using System.Threading.RateLimiting;
using web.BgWorkers;
using web.Data;
using web.Data.Seeds;
using web.Infrastructure.Authentication;
using web.Infrastructure.ErrorHandling;
using web.Infrastructure.Logging;
using web.Infrastructure.Security;
using web.Managers.Mailbox;
using web.Managers.Mailbox.Interfaces;
using web.Managers.Users;
using web.Managers.Users.Interfaces;
using web.Repositories.Logs;
using web.Repositories.Logs.Interfaces;
using web.Repositories.Users;
using web.Repositories.PasswordResetTokens;
using web.Repositories.PasswordResetTokens.Interfaces;
using web.Repositories.Users.Dtos;
using web.Repositories.Users.Interfaces;
using web.Services.AssistantApi;
using web.Services.AssistantApi.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Serilog og log-database (logging.md)
var logDatabaseSettings = new LogDatabaseSettings(builder.Environment.ContentRootPath);
Directory.CreateDirectory(Path.GetDirectoryName(logDatabaseSettings.DatabasePath)!);
builder.Services.AddSingleton(logDatabaseSettings);
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.SQLite(
        sqliteDbPath: logDatabaseSettings.DatabasePath,
        tableName: LogDatabaseSettings.TableName,
        storeTimestampInUtc: true,
        maxDatabaseSize: LogDatabaseSettings.SinkMaxSizeMegabytes,
        rollOver: false));

// Views i views/ (små bogstaver) og anti-forgery på alle formularer (views.md)
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationFormats.Clear();
    options.ViewLocationFormats.Add("/views/{1}/{0}" + RazorViewEngine.ViewExtension);
    options.ViewLocationFormats.Add("/views/Shared/{0}" + RazorViewEngine.ViewExtension);
});

// Bevidst afvigelse (web/.claude/CLAUDE.md, step 24 og 26): anti-forgery-cookien og TempData-cookien (beskeder efter en POST og tokenet til
// Glemt adgangskode?) er Secure, når forespørgslen er https (bag reverse proxyen med forwarded headers). Standarden sætter aldrig Secure.
// Always ville give 500 på alle sider med formularer over http (fx browsertestene).
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
builder.Services.Configure<CookieTempDataProviderOptions>(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHttpClient();

// app.db (dbcontext.md). Data Source er relativ i appsettings og gøres absolut ud fra ContentRootPath.
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddDbContext<WebDbContext>(options => options.UseSqlite(appDb.ToString()));

// Data Protection-nøglerne (login-cookien, anti-forgery og TempData) i app_dbs/keys/, så de ligger på samme volume som databasen
// og overlever en ny container. Ellers bliver alle logget ud ved hver opdatering (program.md og docker.md).
builder.Services.AddDataProtection()
    .SetApplicationName("web")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "app_dbs", "keys")));

// Authentication (authentication.md)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "web.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.EventsType = typeof(UserCookieEvents);
    });

builder.Services.AddScoped<UserCookieEvents>();

// Den indloggede bruger til kald til api (x-user-id og x-user-role)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUser>();

builder.Services.AddAuthorization(options =>
{
    // Alt kræver login, medmindre det har [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
        policy.RequireRole(UserClaimTypes.AdminRole));
});

// Bevidst afvigelse (web/.claude/CLAUDE.md): højst 10 loginforsøg pr. minut pr. IP-adresse.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimitPolicies.Login, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "ukendt",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("RateLimiting:LoginPermitPerMinute", 10),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

// Repositories
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

// Managers
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PasswordResetQueue>();
builder.Services.AddScoped<IUserManager, UserManager>();
builder.Services.AddScoped<IMailboxManager, MailboxManager>();

// Eksterne services
builder.Services.AddScoped<IAssistantApiConfigurationProvider, AssistantApiConfigurationProvider>();
builder.Services.AddScoped<AssistantApiHttpClientFactory>();
builder.Services.AddScoped<IAssistantApiService, AssistantApiService>();

// Workers
builder.Services.AddHostedService<LogCleanupWorker>();
builder.Services.AddHostedService<PasswordResetMailWorker>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<WebDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);

    // Første administrator fra Users:InitialAdmin, kun når tabellen Users er tom (cookieauth.md)
    var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    var initialAdminUserName = app.Configuration["Users:InitialAdmin:UserName"];
    var initialAdminPassword = app.Configuration["Users:InitialAdmin:Password"];
    if (!string.IsNullOrWhiteSpace(initialAdminUserName) && !string.IsNullOrWhiteSpace(initialAdminPassword) &&
        !await userRepository.AnyAsync())
    {
        await userRepository.CreateAsync(new CreateUserDto
        {
            UserName = initialAdminUserName,
            DisplayName = initialAdminUserName,
            Password = initialAdminPassword,
            IsAdmin = true
        });
    }
}

// Websider får fejlsiden. GlobalExceptionHandler logger, så middlewaren skal ikke logge en gang til.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/Home/Error",
    SuppressDiagnosticsCallback = _ => true
});

// Tomme 4xx/5xx-svar viser statussiden
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

// Bevidst afvigelse (web/.claude/CLAUDE.md): sikkerheds-headers på alle svar, også fejl- og statussider.
app.UseMiddleware<SecurityHeadersMiddleware>();

app.UseHttpsRedirection();

// Bevidst afvigelse (web/.claude/CLAUDE.md): WebSockets til relayet for realtidskanalen (RealtimeController). Før UseRouting.
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });

app.UseRouting();

// Bevidst afvigelse (web/.claude/CLAUDE.md): efter UseRouting, så [EnableRateLimiting] på endpoints virker.
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// Statiske filer fra wwwroot/ (anonymt, så login-siden, manifestet og service workeren kan hentes) og standard-routen
app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
