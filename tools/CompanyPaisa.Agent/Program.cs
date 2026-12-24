using CompanyPaisa.Agent;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection(AgentOptions.SectionName));
builder.Services.AddHttpClient("control-plane", c => c.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddSingleton<JobCatalog>();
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
host.Run();
return 0;
