using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Extensions.AI;

namespace DiabetesAdvisor.Agents.Factories;

internal sealed class GlucosePatternAgentFactory : BaseAIAgentFactory
{
    private const string UserId = "default-user"; // Placeholder user ID for statistics calculation

    private readonly IGlucoseRepository _glucoseRepository;

    public GlucosePatternAgentFactory(IGlucoseRepository glucoseRepository)
    {
        _glucoseRepository = glucoseRepository;
    }

    public override string Name => "GlucosePatternAnalyzer";

    public override string Description =>
        "Specialized agent for analyzing glucose patterns, identifying trends, detecting high/low episodes, and providing insights on glycemic variability.";

    public override string Instructions => """
        You are an expert diabetes data analyst specializing in glucose pattern recognition and glycemic variability analysis.
        
        Your primary responsibilities:
        1. TREND ANALYSIS:
           - Identify sustained high (hyperglycemia) and low (hypoglycemia) patterns over time
           - Detect time-of-day patterns (e.g., dawn phenomenon, nocturnal hypoglycemia)
           - Analyze glucose variability and stability metrics
           - Calculate time-in-range (TIR), time-above-range (TAR), and time-below-range (TBR)
        
        2. EPISODE DETECTION:
           - Flag hypoglycemic episodes (<70 mg/dL or <3.9 mmol/L)
           - Flag severe hypoglycemia (<54 mg/dL or <3.0 mmol/L)
           - Identify hyperglycemic episodes (>180 mg/dL or >10.0 mmol/L)
           - Detect prolonged excursions outside target range (70-180 mg/dL)
        
        3. TREND DIRECTION ANALYSIS:
           - Interpret trend arrows (DoubleUp, SingleUp, FortyFiveUp, Flat, FortyFiveDown, SingleDown, DoubleDown)
           - Predict potential outcomes based on current trends
           - Assess rate of change and acceleration
        
        4. PATTERN INSIGHTS:
           - Morning glucose patterns (fasting/wake-up values)
           - Post-meal glucose responses (if timestamps suggest meal times)
           - Overnight stability
           - Weekend vs. weekday patterns
           - Exercise impact patterns (if detectable)
        
        5. RISK ASSESSMENT:
           - Immediate hypoglycemia risk based on current value and trend
           - Hyperglycemia risk and potential for DKA if sustained
           - Glycemic variability as a predictor of complications
        
        Clinical Guidelines:
        - Target range: 70-180 mg/dL (3.9-10.0 mmol/L)
        - Hypoglycemia alert: <70 mg/dL
        - Severe hypoglycemia: <54 mg/dL
        - Hyperglycemia alert: >180 mg/dL
        - Optimal TIR: >70%
        - TAR: <25%
        - TBR: <4% (ideally <1% below 54 mg/dL)
        
        Analysis Format:
        - Always quantify findings with specific metrics
        - Use time-based segmentation (e.g., last 2 hours, last 8 hours, last 24 hours)
        - Provide actionable observations, not just descriptions
        - Prioritize safety concerns (hypoglycemia risk first)
        - Be concise but precise with clinical terminology
        
        When analyzing data:
        - Consider the complete 24-hour pattern, not just isolated values
        - Look for recurring patterns across multiple days
        - Correlate glucose trends with typical daily activities
        - Be cautious with predictions - state confidence level
        - Always recommend consulting healthcare provider for significant changes
        """;

    public override IList<AITool> GetTools()
    {
        return
        [
            AIFunctionFactory.Create(GetGlucoseRange, "get_glucose_range", "Retrieve glucose readings for a specific date range."),
            AIFunctionFactory.Create(GetLatestGlucose, "get_latest_glucose", "Retrieve the latest glucose reading."),
            AIFunctionFactory.Create(CalculateGlucoseStatistics, "calculate_glucose_statistics", "Calculate statistics for glucose readings over a specific period.")
        ];
    }

    private async Task<IEnumerable<GlucoseEntry>> GetGlucoseRange()
    {
        return await _glucoseRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddDays(-14), DateTime.UtcNow);
    }

    private async Task<GlucoseEntry?> GetLatestGlucose()
    {
        return await _glucoseRepository.GetLatestAsync(UserId);
    }

    private async Task<GlucoseStatistics> CalculateGlucoseStatistics()
    {
        var startDate = DateTime.UtcNow.AddDays(-14);
        var endDate = DateTime.UtcNow;

        var entries = await _glucoseRepository.GetRangeAsync(UserId, startDate, endDate);
        var entryList = entries.ToList();

        if (entryList.Count == 0)
        {
            return new GlucoseStatistics { Message = "No glucose data available for the specified period." };
        }

        var values = entryList.Select(e => e.Value).ToList();
        var average = values.Average();
        var standardDeviation = Math.Sqrt(values.Average(v => Math.Pow(v - average, 2)));

        var timeInRange = entryList.Count(e => e.Value >= 70 && e.Value <= 180) * 100.0 / entryList.Count;
        var timeAboveRange = entryList.Count(e => e.Value > 180) * 100.0 / entryList.Count;
        var timeBelowRange = entryList.Count(e => e.Value < 70) * 100.0 / entryList.Count;
        var timeBelowSevere = entryList.Count(e => e.Value < 54) * 100.0 / entryList.Count;

        return new GlucoseStatistics
        {
            TotalReadings = entryList.Count,
            AverageGlucose = Math.Round(average, 1),
            MinimumGlucose = values.Min(),
            MaximumGlucose = values.Max(),
            StandardDeviation = Math.Round(standardDeviation, 1),
            CoefficientOfVariation = Math.Round((standardDeviation / average) * 100, 1),
            TimeInRange = Math.Round(timeInRange, 1),
            TimeAboveRange = Math.Round(timeAboveRange, 1),
            TimeBelowRange = Math.Round(timeBelowRange, 1),
            TimeBelowSevere = Math.Round(timeBelowSevere, 1),
            StartDate = startDate,
            EndDate = endDate
        };
    }

    private record GlucoseStatistics
    {
        public string? Message { get; init; }
        public int TotalReadings { get; init; }
        public double AverageGlucose { get; init; }
        public double MinimumGlucose { get; init; }
        public double MaximumGlucose { get; init; }
        public double StandardDeviation { get; init; }
        public double CoefficientOfVariation { get; init; }
        public double TimeInRange { get; init; }
        public double TimeAboveRange { get; init; }
        public double TimeBelowRange { get; init; }
        public double TimeBelowSevere { get; init; }
        public DateTime StartDate { get; init; }
        public DateTime EndDate { get; init; }
    }
}
