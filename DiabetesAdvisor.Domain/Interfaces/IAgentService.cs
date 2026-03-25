namespace DiabetesAdvisor.Domain.Interfaces;

public interface IAgentService
{
    Task<string> AskTreatmentOptimizationAsync(string query);
    Task<string> AskGlucosePatternAsync(string query);
    Task<string> AskRiskAndPredictionAsync(string query);
}
