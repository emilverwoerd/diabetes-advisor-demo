using DiabetesAdvisor.Domain.Interfaces;
using MediatR;

namespace DiabetesAdvisor.Application.UseCases.Advisor;

public enum AgentType
{
    TreatmentOptimization,
    GlucosePattern,
    PredictionAndRiskAndAction
}

public record AskAdvisorCommand(string Query, AgentType AgentType) : IRequest<string>;

public class AskAdvisorCommandHandler(IAgentService agentService) : IRequestHandler<AskAdvisorCommand, string>
{
    public async Task<string> Handle(AskAdvisorCommand request, CancellationToken cancellationToken)
    {
        return request.AgentType switch
        {
            AgentType.TreatmentOptimization => await agentService.AskTreatmentOptimizationAsync(request.Query),
            AgentType.GlucosePattern => await agentService.AskGlucosePatternAsync(request.Query),
            AgentType.PredictionAndRiskAndAction => await agentService.AskRiskAndPredictionAsync(request.Query),
            _ => throw new ArgumentException($"Unknown agent type: {request.AgentType}")
        };
    }
}
