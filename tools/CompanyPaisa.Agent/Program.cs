using CompanyPaisa.Agent;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
builder.Services.AddWindowsService(o => o.ServiceName = "CompanyPaisaAgent");
builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection(AgentOptions.SectionName));
builder.Services.AddHttpClient("control-plane", c => c.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddSingleton<JobCatalog>();
builder.Services.AddSingleton<AgentStore>();
builder.Services.AddSingleton<ControlPlaneClient>();
builder.Services.AddSingleton<JobRunner>();
builder.Services.AddHostedService<AgentWorker>();

var host = builder.Build();
host.Run();
