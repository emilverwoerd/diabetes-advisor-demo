var builder = DistributedApplication.CreateBuilder(args);

var cosmos = builder.AddAzureCosmosDB("cosmos")
    .RunAsEmulator(emulator =>
    {
        emulator.WithGatewayPort(7777);
        emulator.WithLifetime(ContainerLifetime.Persistent);
    });

var ollama = builder.AddOllama("ollama")
    .WithDataVolume();
var chatModel = ollama.AddModel("chat", "llama3.2");

//var foundry = builder.AddAzureAIFoundry("ai-foundry")
//    .RunAsFoundryLocal();

//var chatModel = foundry.AddDeployment("chat", "phi-3.5-mini", "1", "Microsoft");

var nightscoutUrl = builder.AddParameter("nightscout-url");
//var nightscoutToken = builder.AddParameter("nightscout-token", secret: true);

var apiService = builder.AddProject<Projects.DiabetesAdvisor_ApiService>("apiservice")
    .WithReference(cosmos)
    .WithReference(chatModel)
    .WithHttpHealthCheck("/health")
    .WithHttpEndpoint(80, 8080, "api")
    .WaitFor(chatModel)
    .WaitFor(cosmos);

builder.AddProject<Projects.DiabetesAdvisor_Infrastructure_SyncService>("syncservice")
    .WithReference(cosmos)
    .WithEnvironment("Nightscout__Url", nightscoutUrl)
    //.WithEnvironment("Nightscout__Token", nightscoutToken)
    .WaitFor(cosmos);


// Add a JavaScript application - runs "npm run dev" by default
var frontend = builder.AddViteApp("frontend", "../frontend")
    //.WithEnvironment("VITE_API_BASE_URL", apiService)
    .WithEnvironment("BROWSER", "none")
    .WithEnvironment("VITE_API_BASE_URL", apiService.GetEndpoint("api"))
    .WithEnvironment("VITE_API_TIMEOUT_MS", "3000000")
    //.WithHttpEndpoint(env: "VITE_PORT")
    .WithReference(apiService);

builder.Build().Run();
