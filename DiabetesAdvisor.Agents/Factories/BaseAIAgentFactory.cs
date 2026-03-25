using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace DiabetesAdvisor.Agents.Factories;

internal abstract class BaseAIAgentFactory
{
    public abstract string Name { get; }

    public abstract string Description { get; }

    public abstract string Instructions { get; }

    public virtual IList<AITool> GetTools() => Array.Empty<AITool>();


    public AIAgent CreateAIAgent(IChatClient chatClient)
    {
        var agentOptions = new ChatClientAgentOptions
        {
            Name = Name,
            Description = Description,
            ChatOptions = new ChatOptions
            {
                Tools = GetTools(),
                AllowMultipleToolCalls = true,
                Instructions = Instructions,
            }
        };

        var agent = new ChatClientAgent(chatClient, agentOptions);

        return agent;
    }
}
