using DiabetesAdvisor.Infrastructure.Nightscout;
using DiabetesAdvisor.Infrastructure.Persistence;
using DiabetesAdvisor.Infrastructure.SyncService;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddAspirePersistence();
builder.Services.AddPersistence();

// Nightscout
var nightscoutUrl = builder.Configuration["Nightscout:Url"] ?? "http://localhost:1337";
var nightscoutToken = builder.Configuration["Nightscout:Token"] ?? "";
builder.Services.AddNightscoutClient(nightscoutUrl, nightscoutToken);

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

// Initialize Database
await host.InitializeDatabaseAsync();

host.Run();
