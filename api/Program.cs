using System.Net;
using api.BgWorkers;
using api.Data;
using api.Data.Seeds;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Authentication;
using api.Infrastructure.Connections;
using api.Infrastructure.ErrorHandling;
using api.Infrastructure.Logging;
using api.Infrastructure.Meetings;
using api.Infrastructure.OpenApi;
using api.Infrastructure.Realtime;
using api.Managers.AiServers;
using api.Managers.AiServers.Interfaces;
using api.Managers.Connections;
using api.Managers.Connections.Interfaces;
using api.Managers.Conversations;
using api.Managers.Conversations.Interfaces;
using api.Managers.Documents;
using api.Managers.Documents.Interfaces;
using api.Managers.Embeddings;
using api.Managers.Embeddings.Interfaces;
using api.Managers.Knowledge;
using api.Managers.Knowledge.Interfaces;
using api.Managers.McpServers;
using api.Managers.McpServers.Interfaces;
using api.Managers.MeetingReports;
using api.Managers.MeetingReports.Interfaces;
using api.Managers.Meetings;
using api.Managers.Meetings.Interfaces;
using api.Managers.Memories;
using api.Managers.Memories.Interfaces;
using api.Managers.People;
using api.Managers.People.Interfaces;
using api.Managers.Notifications;
using api.Managers.Notifications.Interfaces;
using api.Managers.Projects;
using api.Managers.Projects.Interfaces;
using api.Managers.Settings;
using api.Managers.Settings.Interfaces;
using api.Managers.Tools;
using api.Managers.Mail;
using api.Managers.Mail.Interfaces;
using api.Managers.Tools.Interfaces;
using api.Managers.UserData;
using api.Managers.UserData.Interfaces;
using api.Managers.WebSearch;
using api.Managers.WebSearch.Interfaces;
using api.Managers.ReadAloud;
using api.Managers.ReadAloud.Interfaces;
using api.Managers.Workspace;
using api.Managers.Workspace.Interfaces;
using api.Repositories.AiServerModels;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.AiServers;
using api.Repositories.AiServers.Interfaces;
using api.Repositories.ApiKeys;
using api.Repositories.ApiKeys.Interfaces;
using api.Repositories.Avatars;
using api.Repositories.Avatars.Interfaces;
using api.Repositories.CalendarEvents;
using api.Repositories.CalendarEvents.Interfaces;
using api.Repositories.Conversations;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.Deliverables;
using api.Repositories.Deliverables.Interfaces;
using api.Repositories.DocumentChunks;
using api.Repositories.DocumentChunks.Interfaces;
using api.Repositories.DocumentFiles;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.Logs;
using api.Repositories.Logs.Interfaces;
using api.Repositories.KnownUsers;
using api.Repositories.KnownUsers.Interfaces;
using api.Repositories.NotificationSettings;
using api.Repositories.NotificationSettings.Interfaces;
using api.Repositories.Notifications;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.PushDevices;
using api.Repositories.PushDevices.Interfaces;
using api.Repositories.Reminders;
using api.Repositories.Reminders.Interfaces;
using api.Repositories.Mailboxes;
using api.Repositories.Mailboxes.Interfaces;
using api.Repositories.MailMessages;
using api.Repositories.MailMessages.Interfaces;
using api.Repositories.McpServers;
using api.Repositories.McpServers.Interfaces;
using api.Repositories.MeetingReports;
using api.Repositories.MeetingReports.Interfaces;
using api.Repositories.Meetings;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.MemoryItems;
using api.Repositories.MemoryItems.Interfaces;
using api.Repositories.ModelOperations;
using api.Repositories.ModelOperations.Interfaces;
using api.Repositories.ModelRoles;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.Projects;
using api.Repositories.Projects.Interfaces;
using api.Repositories.TaskItems;
using api.Repositories.TaskItems.Interfaces;
using api.Repositories.ToolPermissions;
using api.Repositories.ToolPermissions.Interfaces;
using api.Repositories.TranscriptSegments;
using api.Repositories.TranscriptSegments.Interfaces;
using api.Repositories.UserSettings;
using api.Repositories.UserSettings.Interfaces;
using api.Repositories.WebSearchProviders;
using api.Repositories.WebSearchProviders.Interfaces;
using api.Repositories.SpeechAbbreviations;
using api.Repositories.SpeechAbbreviations.Interfaces;
using api.Repositories.People;
using api.Repositories.People.Interfaces;
using api.Repositories.ReadAloudProfiles;
using api.Repositories.ReadAloudProfiles.Interfaces;
using api.Repositories.WorkFiles;
using api.Repositories.WorkFiles.Interfaces;
using api.Services.KoboldCpp;
using api.Services.LiteLlm;
using api.Services.LlamaCpp;
using api.Services.LlamaSwap;
using api.Services.LmStudio;
using api.Services.LocalAi;
using api.Services.Mcp;
using api.Services.Mcp.Interfaces;
using api.Services.Ollama;
using api.Services.OpenAiCompatible;
using api.Services.Piper;
using api.Services.SherpaAsr;
using api.Services.SearXng;
using api.Services.SearXng.Interfaces;
using api.Services.Sglang;
using api.Services.TabbyApi;
using api.Services.Tei;
using api.Services.TextGen;
using api.Services.Tgi;
using api.Services.Vllm;
using api.Services.WebPage;
using api.Services.WebPage.Interfaces;
using api.Services.Mail;
using api.Services.WebPush;
using api.Services.WebPush.Interfaces;
using api.Services.Xinference;
using api.Tools;
using api.Tools.Calculator;
using api.Tools.Chart;
using api.Tools.CalendarEventCreating;
using api.Tools.CalendarEventDeleting;
using api.Tools.CalendarEventUpdating;
using api.Tools.CalendarReading;
using api.Tools.ConversationSearching;
using api.Tools.DateAndTime;
using api.Tools.DeliverableCreating;
using api.Tools.Diagram;
using api.Tools.DocumentDeleting;
using api.Tools.DocumentExporting;
using api.Tools.DocumentMoving;
using api.Tools.DocumentReading;
using api.Tools.DocumentReadingAloud;
using api.Tools.DocumentWriting;
using api.Tools.FreeTimeFinding;
using api.Tools.Mcp;
using api.Tools.MeetingReportReading;
using api.Tools.MeetingSearching;
using api.Tools.MemorySearching;
using api.Tools.PeopleFinding;
using api.Tools.PeopleReading;
using api.Tools.PersonCreating;
using api.Tools.TechnicalNotes;
using api.Tools.PersonFactAdding;
using api.Tools.ProjectBriefUpdating;
using api.Tools.ProjectCreating;
using api.Tools.ProjectLinking;
using api.Tools.ProjectNoteAdding;
using api.Tools.ProjectOpening;
using api.Tools.ProjectReading;
using api.Tools.ReminderCreating;
using api.Tools.ReminderDeleting;
using api.Tools.MailReading;
using api.Tools.MailSending;
using api.Tools.MailReplying;
using api.Tools.MailAttachmentSaving;
using api.Tools.MailDeleting;
using api.Tools.ReminderListing;
using api.Tools.ProjectSearching;
using api.Tools.Remembering;
using api.Tools.TaskCreating;
using api.Tools.TranscriptReading;
using api.Tools.WebReading;
using api.Tools.WebSearching;
using api.Tools.Workspace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Navn og miljø-badge til OpenAPI og Swagger UI (swagger.md)
var apiName = builder.Configuration["Api:Name"] ?? "api";
var environmentName = builder.Environment.EnvironmentName;
var environmentBadgeColor = environmentName switch
{
    "Production" => "brightgreen",
    "Development" => "orange",
    _ => "yellow"
};
var environmentBadgeMarkdown =
    $"![{environmentName}](https://img.shields.io/badge/env-{Uri.EscapeDataString(environmentName)}-{environmentBadgeColor})";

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

builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// OpenAPI (swagger.md)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<ApiKeySecuritySchemeTransformer>();
    options.AddDocumentTransformer<UserContextSecuritySchemeTransformer>();
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = apiName;
        document.Info.Description = environmentBadgeMarkdown;
        document.Servers?.Clear();
        return Task.CompletedTask;
    });
});

builder.Services.AddHttpClient();

// app.db (dbcontext.md). Data Source er relativ i appsettings og gøres absolut ud fra ContentRootPath.
var appDb = new SqliteConnectionStringBuilder(builder.Configuration.GetConnectionString("Default") ?? "Data Source=app_dbs/app.db");
appDb.DataSource = Path.Combine(builder.Environment.ContentRootPath, appDb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(appDb.DataSource)!);
builder.Services.AddDbContext<ApiDbContext>(options => options.UseSqlite(appDb.ToString()));

// Kryptering af secrets til forbindelser, der sættes op i brugerfladen (connections.md regel 2)
builder.Services.AddSingleton<ConnectionSecretProtector>();

// Om en håndfri tale-samtale er i gang (infrastructure/Realtime/), så baggrundsjob kan holde pause (step 12).
builder.Services.AddSingleton<VoiceActivity>();
builder.Services.AddSingleton<PromptPrimeCache>();

// De åbne forbindelser på realtidskanalen pr. bruger (infrastructure/Realtime/), så baggrundsjob kan sende til brugerens sider (step 17).
builder.Services.AddSingleton<RealtimeConnections>();

// Svaret på realtidskanalen i dette scope, så værktøjet Læs dokument op kan nå forbindelsens oplæsning (infrastructure/Realtime/, step 56).
builder.Services.AddScoped<RealtimeAnswerContext>();

// Opdelingen af mødets lyd i ytringer (infrastructure/Meetings/, step 33): Silero VAD, når modelfilen er hentet, ellers opdeling efter lydniveau.
builder.Services.AddSingleton<MeetingSegmenters>();

// Mødeoptagelserne, der kører lige nu (infrastructure/Meetings/, step 15). De lever videre, når forbindelsen falder.
builder.Services.AddSingleton<MeetingRecordings>();

// Hvilke brugere api har set i dag med hvilken rolle (infrastructure/Authentication/, step 19), så KnownUsers kun skrives én gang om dagen.
builder.Services.AddSingleton<KnownUserCache>();

// Authentication (authentication.md)
builder.Services.AddAuthentication(ApiKeyAuthenticationOptions.Scheme)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationOptions.Scheme, null);

builder.Services.AddAuthorization(options =>
{
    // Alt kræver en nøgle, medmindre det har [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.MasterKeyOnly, policy =>
        policy.RequireClaim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Master));

    // Bruger-kontekst fra web (x-user-id og x-user-role fra en nøgle, der må handle på vegne af brugere).
    options.AddPolicy(AuthorizationPolicies.UserContext, policy =>
        policy.RequireClaim(ApiKeyClaimTypes.UserId));
    options.AddPolicy(AuthorizationPolicies.AdminUser, policy =>
        policy.RequireClaim(ApiKeyClaimTypes.UserId).RequireRole(ApiKeyClaimTypes.AdminRole));

    // Den betroede klient (web) uden bruger-kontekst, fx systemets mails til Glemt adgangskode? (step 20).
    options.AddPolicy(AuthorizationPolicies.TrustedClient, policy =>
        policy.RequireClaim(ApiKeyClaimTypes.CanActOnBehalfOfUsers, "true"));
});

// Repositories
builder.Services.AddScoped<ILogRepository, LogRepository>();
builder.Services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
builder.Services.AddScoped<IAiServerRepository, AiServerRepository>();
builder.Services.AddScoped<IAiServerModelRepository, AiServerModelRepository>();
builder.Services.AddScoped<IModelOperationRepository, ModelOperationRepository>();
builder.Services.AddScoped<IModelRoleRepository, ModelRoleRepository>();
builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
builder.Services.AddScoped<IToolPermissionRepository, ToolPermissionRepository>();
builder.Services.AddScoped<IUserSettingRepository, UserSettingRepository>();
builder.Services.AddScoped<IAvatarRepository, AvatarRepository>();
builder.Services.AddScoped<IDocumentFolderRepository, DocumentFolderRepository>();
builder.Services.AddScoped<IDocumentFileRepository, DocumentFileRepository>();
builder.Services.AddScoped<IDocumentChunkRepository, DocumentChunkRepository>();
builder.Services.AddScoped<IWebSearchProviderRepository, WebSearchProviderRepository>();
builder.Services.AddScoped<IMcpServerRepository, McpServerRepository>();
builder.Services.AddScoped<IMemoryItemRepository, MemoryItemRepository>();
builder.Services.AddScoped<IMeetingRepository, MeetingRepository>();
builder.Services.AddScoped<ITranscriptSegmentRepository, TranscriptSegmentRepository>();
builder.Services.AddScoped<IMeetingReportRepository, MeetingReportRepository>();
builder.Services.AddScoped<ITaskItemRepository, TaskItemRepository>();
builder.Services.AddScoped<IDeliverableRepository, DeliverableRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IPushDeviceRepository, PushDeviceRepository>();
builder.Services.AddScoped<IReminderRepository, ReminderRepository>();
builder.Services.AddScoped<IKnownUserRepository, KnownUserRepository>();
builder.Services.AddScoped<INotificationSettingRepository, NotificationSettingRepository>();
builder.Services.AddScoped<IMailboxRepository, MailboxRepository>();
builder.Services.AddScoped<IMailMessageRepository, MailMessageRepository>();
builder.Services.AddScoped<ICalendarEventRepository, CalendarEventRepository>();
builder.Services.AddScoped<IWorkFileRepository, WorkFileRepository>();
builder.Services.AddScoped<ISpeechAbbreviationRepository, SpeechAbbreviationRepository>();
builder.Services.AddScoped<IReadAloudProfileRepository, ReadAloudProfileRepository>();
builder.Services.AddScoped<IPersonRepository, PersonRepository>();

// Managers
builder.Services.AddScoped<IUserDataManager, UserDataManager>();
builder.Services.AddScoped<IAiServerManager, AiServerManager>();
builder.Services.AddScoped<IConnectionsManager, ConnectionsManager>();
builder.Services.AddScoped<IConversationManager, ConversationManager>();
builder.Services.AddScoped<IToolManager, ToolManager>();
builder.Services.AddScoped<ISettingsManager, SettingsManager>();
builder.Services.AddScoped<IDocumentManager, DocumentManager>();
builder.Services.AddScoped<IKnowledgeManager, KnowledgeManager>();
builder.Services.AddScoped<IWebSearchManager, WebSearchManager>();
builder.Services.AddScoped<IMcpServerManager, McpServerManager>();
builder.Services.AddScoped<IMemoryManager, MemoryManager>();
builder.Services.AddScoped<IMeetingManager, MeetingManager>();
builder.Services.AddScoped<IMeetingReportManager, MeetingReportManager>();
builder.Services.AddScoped<IProjectManager, ProjectManager>();
builder.Services.AddScoped<INotificationManager, NotificationManager>();
builder.Services.AddScoped<IMailManager, MailManager>();
builder.Services.AddScoped<IEmbeddingManager, EmbeddingManager>();
builder.Services.AddScoped<IWorkspaceManager, WorkspaceManager>();
builder.Services.AddScoped<IReadAloudManager, ReadAloudManager>();
builder.Services.AddScoped<IPersonManager, PersonManager>();

// Eksterne services
// Søgetjenesten til websøgning (connections.md): adressen gives med ved hvert kald, kort connect-timeout og ingen redirects (regel 7 og 11).
builder.Services.AddHttpClient(SearXngService.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(5),
        AllowAutoRedirect = false
    });
builder.Services.AddScoped<ISearXngService, SearXngService>();
// Læs webside: forbinder kun til offentlige adresser (også efter DNS-opslaget), følger ikke selv redirects, og ingen cookies eller proxy.
builder.Services.AddHttpClient(WebPageService.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(5),
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectCallback = PublicAddressConnector.ConnectAsync
    });
builder.Services.AddScoped<IWebPageService, WebPageService>();
// Eksterne MCP-servere: adressen er sat op af en administrator, så klienten må nå det lokale net, men følger ikke redirects (connections.md regel 7 og 11).
builder.Services.AddHttpClient(McpService.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(5),
        AllowAutoRedirect = false
    });
builder.Services.AddScoped<IMcpService, McpService>();
// Web Push (step 19): kun kendte push-tjenester over https (WebPushHosts), kort connect-timeout, ingen redirects og ingen cookies.
// Nøglerne kommer fra WebPush:PublicKey og WebPush:PrivateKey eller laves første gang og gemmes krypteret i app_dbs/keys/vapid.json.
builder.Services.AddHttpClient(WebPushService.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(5),
        AllowAutoRedirect = false,
        UseCookies = false
    });
builder.Services.AddSingleton<WebPushKeyStore>();
builder.Services.AddScoped<IWebPushService, WebPushService>();

// Assistentens postkasse (step 20): IMAP og SMTP med MailKit. Forbindelsen gives med ved hvert kald (connections.md). MailTlsOptions er tom i appen,
// så kun certifikater, systemet stoler på, accepteres. Testene sætter certifikatet fra deres falske servere.
builder.Services.AddSingleton<MailTlsOptions>();
builder.Services.AddScoped<api.Services.Mail.Interfaces.IMailService, MailService>();

// AI-adaptere (aiservers.md regel 13): kort connect-timeout og ingen redirects til andre adresser (connections.md regel 7 og 11)
builder.Services.AddHttpClient(AiAdapterFactory.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(5),
        AllowAutoRedirect = false
    });
// Find automatisk viser forslagene i denne rækkefølge: servertyperne med egne udvidelser før den generiske OpenAI-kompatible.
builder.Services.AddScoped<IAiServerAdapter, OllamaService>();
builder.Services.AddScoped<IAiServerAdapter, LocalAiService>();
builder.Services.AddScoped<IAiServerAdapter, LlamaCppService>();
builder.Services.AddScoped<IAiServerAdapter, LlamaSwapService>();
builder.Services.AddScoped<IAiServerAdapter, VllmService>();
builder.Services.AddScoped<IAiServerAdapter, LmStudioService>();
builder.Services.AddScoped<IAiServerAdapter, SglangService>();
builder.Services.AddScoped<IAiServerAdapter, TgiService>();
builder.Services.AddScoped<IAiServerAdapter, TeiService>();
builder.Services.AddScoped<IAiServerAdapter, TabbyApiService>();
builder.Services.AddScoped<IAiServerAdapter, KoboldCppService>();
builder.Services.AddScoped<IAiServerAdapter, TextGenService>();
builder.Services.AddScoped<IAiServerAdapter, LiteLlmService>();
builder.Services.AddScoped<IAiServerAdapter, XinferenceService>();
// Den indbyggede Piper til tale ud (services/Piper/) har ingen adresse og findes aldrig af Find automatisk.
// Stemmerne hentes fra en fast adresse i koden (Piper:VoiceDownloadUrl), som omdirigerer til GitHubs filserver,
// så den klient følger omdirigeringer. Stemmenavnet er tjekket mod Pipers mønster, før det kommer i adressen.
builder.Services.AddHttpClient(PiperService.DownloadClientName, client => client.Timeout = TimeSpan.FromMinutes(15));
builder.Services.AddSingleton<PiperVoiceStore>();
builder.Services.AddScoped<IAiServerAdapter, PiperService>();
// Den indbyggede talegenkendelse (services/SherpaAsr/) til tale ind, ligesom Piper uden adresse. Modellerne hentes fra sherpa-onnx' udgivelse
// asr-models (SherpaAsr:ModelDownloadUrl), som omdirigerer til GitHubs filserver. Navnet er tjekket mod et mønster, før det kommer i adressen.
builder.Services.AddHttpClient(SherpaAsrService.DownloadClientName, client => client.Timeout = TimeSpan.FromMinutes(30));
builder.Services.AddSingleton<SherpaAsrModelStore>();
builder.Services.AddScoped<IAiServerAdapter, SherpaAsrService>();
builder.Services.AddScoped<IAiServerAdapter, OpenAiCompatibleService>();
builder.Services.AddScoped<AiAdapterFactory>();

// Værktøjer, sprogmodellen kan kalde (tools.md regel 16)
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ITool, DateAndTimeTool>();
builder.Services.AddScoped<ITool, CalculatorTool>();
builder.Services.AddScoped<ITool, ChartTool>();
builder.Services.AddScoped<ITool, DiagramTool>();
builder.Services.AddScoped<ITool, DocumentReadingTool>();
builder.Services.AddScoped<ITool, DocumentWritingTool>();
builder.Services.AddScoped<ITool, DocumentMovingTool>();
builder.Services.AddScoped<ITool, DocumentDeletingTool>();
builder.Services.AddScoped<ITool, DocumentExportingTool>();
builder.Services.AddScoped<ITool, WebSearchTool>();
builder.Services.AddScoped<ITool, WebPageTool>();
builder.Services.AddScoped<ITool, RememberTool>();
builder.Services.AddScoped<ITool, MemorySearchTool>();
builder.Services.AddScoped<ITool, ConversationSearchTool>();
builder.Services.AddScoped<ITool, PeopleFindingTool>();
builder.Services.AddScoped<ITool, PeopleReadingTool>();
builder.Services.AddScoped<ITool, PersonFactAddingTool>();
builder.Services.AddScoped<ITool, PersonCreatingTool>();
builder.Services.AddScoped<ITool, TechnicalNotesTool>();
builder.Services.AddScoped<ITool, MeetingSearchTool>();
builder.Services.AddScoped<ITool, TranscriptReadingTool>();
builder.Services.AddScoped<ITool, MeetingReportReadingTool>();
builder.Services.AddScoped<ITool, DeliverableCreatingTool>();
builder.Services.AddScoped<ITool, ProjectSearchingTool>();
builder.Services.AddScoped<ITool, ProjectLinkingTool>();
builder.Services.AddScoped<ITool, ProjectOpeningTool>();
builder.Services.AddScoped<ITool, ProjectCreatingTool>();
builder.Services.AddScoped<ITool, ProjectBriefUpdatingTool>();
builder.Services.AddScoped<ITool, ProjectReadingTool>();
builder.Services.AddScoped<ITool, ProjectNoteAddingTool>();
builder.Services.AddScoped<ITool, TaskCreatingTool>();
builder.Services.AddScoped<ITool, ReminderCreatingTool>();
builder.Services.AddScoped<ITool, ReminderListingTool>();
builder.Services.AddScoped<ITool, ReminderDeletingTool>();
builder.Services.AddScoped<ITool, MailReadingTool>();
builder.Services.AddScoped<ITool, MailSendingTool>();
builder.Services.AddScoped<ITool, MailReplyingTool>();
builder.Services.AddScoped<ITool, MailAttachmentSavingTool>();
builder.Services.AddScoped<ITool, MailDeletingTool>();
builder.Services.AddScoped<ITool, CalendarReadingTool>();
builder.Services.AddScoped<ITool, FreeTimeFindingTool>();
builder.Services.AddScoped<ITool, CalendarEventCreatingTool>();
builder.Services.AddScoped<ITool, CalendarEventUpdatingTool>();
builder.Services.AddScoped<ITool, CalendarEventDeletingTool>();
builder.Services.AddScoped<ITool, WorkspaceTool>();
builder.Services.AddScoped<ITool, DocumentReadingAloudTool>();
// Værktøjerne fra eksterne MCP-servere bygges ud fra databasen (tools/Mcp/).
builder.Services.AddScoped<IToolSource, McpToolSource>();
builder.Services.AddScoped<ToolRegistry>();

// Workers
builder.Services.AddHostedService<LogCleanupWorker>();
builder.Services.AddHostedService<ModelOperationWorker>();
builder.Services.AddHostedService<ConnectionHealthWorker>();
builder.Services.AddHostedService<DocumentIndexingWorker>();
builder.Services.AddHostedService<DocumentTrashWorker>();
builder.Services.AddHostedService<MemoryWorker>();
builder.Services.AddHostedService<MeetingRecordingWorker>();
builder.Services.AddHostedService<MeetingReportWorker>();
builder.Services.AddHostedService<LiveSuggestionWorker>();
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddHostedService<MailWorker>();
builder.Services.AddHostedService<EmbeddingWorker>();
builder.Services.AddHostedService<WorkspaceCleanupWorker>();
builder.Services.AddHostedService<DocumentMarkdownMigrationWorker>();
builder.Services.AddHostedService<ProjectBriefWorker>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
    await dbContext.Database.MigrateAsync();
    await DataSeeder.SeedAsync(dbContext);
}

// Exceptions og tomme 4xx/5xx-svar bliver til ProblemDetails (errorhandling.md)
app.UseExceptionHandler();
app.UseStatusCodePages();

// GET / -> Swagger UI. Middleware, ikke et endpoint (swagger.md).
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/" && HttpMethods.IsGet(context.Request.Method))
    {
        context.Response.Redirect("/swagger");
        return;
    }

    await next();
});
app.MapOpenApi().AllowAnonymous();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", apiName);
    options.DocumentTitle = apiName;
    options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    options.DefaultModelsExpandDepth(-1);
});

app.UseHttpsRedirection();

// Bevidst afvigelse (api/.claude/CLAUDE.md): WebSockets til realtidskanalen (RealtimeController). Før UseRouting.
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
