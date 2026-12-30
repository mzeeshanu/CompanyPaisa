using CompanyPaisa.Agent;
using CompanyPaisa.Agent.Setup;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Options;

// CompanyPaisaSetup.exe runs this once the program is in its folder.
if (args is ["setup", ..] && OperatingSystem.IsWindows()) return await SetupCommand.RunAsync(args[1..], Console.In, Console.WriteLine);

// The installed worker keeps its settings outside its own folder, which every update replaces.
var settingsFile = ProtectedSettings.FileName;
if (args is ["--settings", var given, ..]) (settingsFile, args) = (Path.GetFullPath(given), args[2..]);

// "data get" and "data publish" (tools/data.ps1) are one-off commands, beside the agent that is running.
var command = args is ["data", _, ..] ? args[1..] : null;

var asService = OperatingSystem.IsWindows() && WindowsServiceHelpers.IsWindowsService();
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = command is null ? args : [],
    ContentRootPath = asService ? AppContext.BaseDirectory : null   // Windows starts a service in System32
});
builder.Services.AddWindowsService();   // does nothing when it isn't one
if (command is not null) builder.Logging.ClearProviders();   // it says itself what it does

builder.Configuration.AddJsonFile(settingsFile, optional: true, reloadOnChange: true);
builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection(AgentOptions.SectionName));
if (OperatingSystem.IsWindows()) builder.Services.AddSingleton<ISecretProtector, WindowsSecretProtector>();
builder.Services.AddSingleton(services => new ProtectedSettings(services.GetService<ISecretProtector>(), services.GetRequiredService<ILogger<ProtectedSettings>>()));
builder.Services.AddSingleton<IPostConfigureOptions<AgentOptions>>(services => services.GetRequiredService<ProtectedSettings>());
builder.Services.AddHttpClient("control-plane", c => c.Timeout = TimeSpan.FromSeconds(15));
// Longer than Cloudflare waits (100 s), so its answer is seen. Redirects aren't followed: one means Access wants a sign-in.
builder.Services.AddHttpClient("ingestion", (services, c) =>
{
    c.BaseAddress = new Uri(services.GetRequiredService<IOptions<AgentOptions>>().Value.ControlPlaneUrl);
    c.Timeout = TimeSpan.FromMinutes(3);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton(services => new HttpIngestionApi(
    services.GetRequiredService<IHttpClientFactory>().CreateClient("ingestion"), services.GetRequiredService<IOptions<AgentOptions>>().Value.Credentials()));
builder.Services.AddSingleton(services => new PublisherSettings(
    // A folder of its own for the command: the running agent may be using the other one.
    Path.Combine(services.GetRequiredService<IOptions<AgentOptions>>().Value.ResolveIngestionFolder(), command is null ? "" : LocalData.JobId),
    typeof(SendDataJob).Assembly.GetName().Version?.ToString(3) ?? "1.0.0",
    // Somebody is waiting for the command, so it gives up sooner than a job at night.
    command is null ? null : [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)]));
builder.Services.AddSingleton<IPublishedData>(services => new ApiDataSetPublisher(services.GetRequiredService<HttpIngestionApi>(), services.GetRequiredService<PublisherSettings>()));
builder.Services.AddSingleton<IWorkerFiles>(services => new WorkerFiles(services.GetRequiredService<HttpIngestionApi>(), services.GetRequiredService<PublisherSettings>()));
builder.Services.AddSingleton<IDataSetPublisher>(services => services.GetRequiredService<IPublishedData>());
builder.Services.AddSingleton<SendDataJob>();
builder.Services.AddSingleton<IJobTurns>(services => new JobTurns(services.GetRequiredService<HttpIngestionApi>(),
    command is null ? TurnTimes.Default : TurnTimes.Default with { Retries = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)] }));
builder.Services.AddSingleton(services =>
{
    var agent = services.GetRequiredService<IOptions<AgentOptions>>().Value;
    return new JobCatalog(agent.HasDataFolder
        ? WorkerJobs.Create(new ImporterJobs(services.GetRequiredService<IPublishedData>(), services.GetRequiredService<IWorkerFiles>(), ImporterSettings.From(agent)),
            services.GetRequiredService<IJobTurns>())
        : RepositoryJobs.Create(services.GetRequiredService<SendDataJob>()));
});
builder.Services.AddSingleton<AgentStore>();
builder.Services.AddSingleton<ControlPlaneClient>();
builder.Services.AddSingleton<JobRunner>();
builder.Services.AddHostedService<AgentWorker>();

var host = builder.Build();
if (command is not null)
{
    using var stop = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
    using (host)
    {
        var services = host.Services;
        return await new LocalData(services.GetRequiredService<IPublishedData>(), services.GetRequiredService<IWorkerFiles>(), services.GetRequiredService<IJobTurns>(),
            services.GetRequiredService<IOptions<AgentOptions>>().Value.HasDataFolder).RunAsync(command, Console.WriteLine, stop.Token);
    }
}
using var claim = SingleAgent.TryClaim(out var refusal, SingleAgent.NameFor(host.Services.GetRequiredService<IOptions<AgentOptions>>().Value.Instance));
if (claim is null)
{
    host.Services.GetRequiredService<ILogger<SingleAgent>>().LogError("{Reason}", refusal);
    host.Dispose();   // writes the log out
    return 1;
}
host.Services.GetRequiredService<ProtectedSettings>().Protect(Path.Combine(builder.Environment.ContentRootPath, settingsFile));
await host.RunAsync();
return 0;
