using tale.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Ollama på testserveren. Lang timeout, fordi kold indlæsning af en model kan tage over et minut.
builder.Services.AddHttpClient<OllamaClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Ollama:BaseUrl"]!.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromMinutes(15);
});
builder.Services.AddHttpClient();

builder.Services.AddSingleton<DataPaths>();
builder.Services.AddSingleton<ResultWriter>();
builder.Services.AddSingleton<PiperTts>();
builder.Services.AddSingleton<WindowsTts>();
builder.Services.AddSingleton<TestDataStore>();
builder.Services.AddScoped<SpeechToText>();

var app = builder.Build();

// Kun til målinger på localhost: ingen login, ingen https.
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();
