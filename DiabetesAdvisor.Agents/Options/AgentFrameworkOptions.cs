namespace DiabetesAdvisor.Agents.Options;

public sealed class AgentFrameworkOptions
{
    public const string SectionName = "AgentFramework";

    public string AgentName { get; set; } = "DiabetesAdvisor";
    public string? Instructions { get; set; }
        = "You are a diabetes management copilot. Provide evidence-based, actionable coaching focused on glucose stability and safety.";
    public float Temperature { get; set; } = 0.2f;
    public int MaxOutputTokens { get; set; } = 800;
    public GitHubModelOptions GitHubModels { get; set; } = new();
}

public sealed class GitHubModelOptions
{
    public string Model { get; set; } = "gpt-4o-mini";
    public string Endpoint { get; set; } = "https://models.github.ai/inference";
    public string? ApiKey { get; set; }
        = null;
    public string ApiKeyEnvironmentVariable { get; set; } = "GITHUB_TOKEN";
}
