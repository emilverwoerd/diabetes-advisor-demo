using DiabetesAdvisor.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddAspirePersistence();
builder.Services.AddPersistence();

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();
app.MapMcp();

// Initialize Database
await app.InitializeDatabaseAsync();

app.Run();
