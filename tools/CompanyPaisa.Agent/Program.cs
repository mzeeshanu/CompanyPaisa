using CompanyPaisa.Agent;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddJsonFile(ProtectedSettings.FileName, optional: true, reloadOnChange: true);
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
    services.GetRequiredService<IOptions<AgentOptions>>().Value.ResolveIngestionFolder(),
    typeof(SendDataJob).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"));
builder.Services.AddSingleton<IPublishedData>(services => new ApiDataSetPublisher(services.GetRequiredService<HttpIngestionApi>(), services.GetRequiredService<PublisherSettings>()));
builder.Services.AddSingleton<IWorkerFiles>(services => new WorkerFiles(services.GetRequiredService<HttpIngestionApi>(), services.GetRequiredService<PublisherSettings>()));
builder.Services.AddSingleton<IDataSetPublisher>(services => services.GetRequiredService<IPublishedData>());
builder.Services.AddSingleton<SendDataJob>();
builder.Services.AddSingleton(services =>
{
    var agent = services.GetRequiredService<IOptions<AgentOptions>>().Value;
    return new JobCatalog(agent.HasDataFolder
        ? WorkerJobs.Create(new ImporterJobs(services.GetRequiredService<IPublishedData>(), services.GetRequiredService<IWorkerFiles>(), ImporterSettings.From(agent)),
            new JobTurns(services.GetRequiredService<HttpIngestionApi>(), TurnTimes.Default))
        : RepositoryJobs.Create(services.GetRequiredService<SendDataJob>()));
});
builder.Services.AddSingleton<AgentStore>();
builder.Services.AddSingleton<ControlPlaneClient>();
builder.Services.AddSingleton<JobRunner>();
builder.Services.AddHostedService<AgentWorker>();

var host = builder.Build();
using var claim = SingleAgent.TryClaim(out var refusal);
if (claim is null)
{
    host.Services.GetRequiredService<ILogger<SingleAgent>>().LogError("{Reason}", refusal);
    host.Dispose();   // writes the log out
    return 1;
}
host.Services.GetRequiredService<ProtectedSettings>().Protect(Path.Combine(builder.Environment.ContentRootPath, ProtectedSettings.FileName));
host.Run();
return 0;
