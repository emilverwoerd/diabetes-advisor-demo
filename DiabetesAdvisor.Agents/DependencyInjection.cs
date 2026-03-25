using DiabetesAdvisor.Agents.Factories;
using DiabetesAdvisor.Agents.Services;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DiabetesAdvisor.Agents;

public static class DependencyInjection
{
    public static void AddAspireAI(this IHostApplicationBuilder builder)
    {
        builder.AddOllamaApiClient("chat")
        .AddChatClient()
        .UseFunctionInvocation()
        .UseOpenTelemetry(configure: c =>
            c.EnableSensitiveData = builder.Environment.IsDevelopment());


        //builder.AddAzureChatCompletionsClient(connectionName: "chat")
        //    .AddChatClient()
        //    .UseFunctionInvocation()
        //    .UseOpenTelemetry(configure: c =>
        //        c.EnableSensitiveData = builder.Environment.IsDevelopment());
    }

    public static IServiceCollection AddAgents(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddKeyedScoped<AIAgent>("GlucosePatternAgent", (sp, _) =>
        {
            var chatClient = sp.GetRequiredService<IChatClient>();
            var glucoseRepository = sp.GetRequiredService<Domain.Interfaces.IGlucoseRepository>();

            var agentBuilder = new GlucosePatternAgentFactory(glucoseRepository);
            return agentBuilder.CreateAIAgent(chatClient);
        });

        services.AddKeyedScoped<AIAgent>("TreatmentOptimizationAgent", (sp, _) =>
        {
            var chatClient = sp.GetRequiredService<IChatClient>();
            var treatmentRepository = sp.GetRequiredService<Domain.Interfaces.ITreatmentRepository>();
            var glucoseRepository = sp.GetRequiredService<Domain.Interfaces.IGlucoseRepository>();
            var userProfileRepository = sp.GetRequiredService<Domain.Interfaces.IUserProfileRepository>();

            var agentBuilder = new TreatmentOptimizationAgentFactory(treatmentRepository, userProfileRepository, glucoseRepository);
            return agentBuilder.CreateAIAgent(chatClient);
        });

        services.AddKeyedScoped<AIAgent>("PredictionAgent", (sp, _) =>
        {
            var chatClient = sp.GetRequiredService<IChatClient>();
            var glucoseRepository = sp.GetRequiredService<Domain.Interfaces.IGlucoseRepository>();
            var treatmentRepository = sp.GetRequiredService<Domain.Interfaces.ITreatmentRepository>();

            var agentBuilder = new PredictionAgentFactory(glucoseRepository, treatmentRepository);
            return agentBuilder.CreateAIAgent(chatClient);
        });

        services.AddKeyedScoped<AIAgent>("RiskAndActionAgent", (sp, _) =>
        {
            var chatClient = sp.GetRequiredService<IChatClient>();
            var glucoseRepository = sp.GetRequiredService<Domain.Interfaces.IGlucoseRepository>();
            var treatmentRepository = sp.GetRequiredService<Domain.Interfaces.ITreatmentRepository>();
            var userProfileRepository = sp.GetRequiredService<Domain.Interfaces.IUserProfileRepository>();

            var agentBuilder = new RiskAndActionAgentFactory(glucoseRepository, treatmentRepository, userProfileRepository);
            return agentBuilder.CreateAIAgent(chatClient);
        });

        services.AddKeyedScoped<AIAgent>("TriageAgent", (sp, _) =>
        {
            var chatClient = sp.GetRequiredService<IChatClient>();

            var agentBuilder = new TriageAgentFactory();
            return agentBuilder.CreateAIAgent(chatClient);
        });


        services.AddScoped<IAgentService, AgentService>();

        return services;
    }
}
