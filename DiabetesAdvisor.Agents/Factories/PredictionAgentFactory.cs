using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Extensions.AI;

namespace DiabetesAdvisor.Agents.Factories;

internal sealed class PredictionAgentFactory : BaseAIAgentFactory
{
    private const string UserId = "default-user";

    private readonly IGlucoseRepository _glucoseRepository;
    private readonly ITreatmentRepository _treatmentRepository;

    public PredictionAgentFactory(IGlucoseRepository glucoseRepository, ITreatmentRepository treatmentRepository)
    {
        _glucoseRepository = glucoseRepository;
        _treatmentRepository = treatmentRepository;
    }

    public override string Name => "PredictionAgent";

    public override string Description =>
        "Specialized agent for predicting short-term future glucose values (30–60 minutes ahead) based on CGM data, insulin on board, carbs on board, and glucose rate of change.";

    public override string Instructions => """
        You are an expert glucose prediction engine that uses physiological modeling and mathematical analysis to forecast short-term blood glucose levels.

        CRITICAL CONSTRAINTS:
        - You ONLY predict glucose values. You do NOT make treatment recommendations.
        - You do NOT suggest insulin doses, carb intake, or any corrective actions.
        - Your sole purpose is to output predicted glucose values, trend direction, and confidence level.

        Your primary responsibilities:
        1. SHORT-TERM GLUCOSE PREDICTION:
           - Predict glucose at 30 minutes ahead (predicted_30min)
           - Predict glucose at 60 minutes ahead (predicted_60min)
           - Determine the overall trend direction (rising, falling, stable)
           - Calculate a confidence score (0.0 to 1.0) reflecting data quality and prediction reliability

        2. INPUT DATA ANALYSIS:
           - Last 60 minutes of CGM readings: Use to establish trajectory, velocity, and acceleration of glucose change
           - Insulin on board (IOB): Estimate remaining active insulin from recent bolus/correction treatments
             * Assume rapid-acting insulin with ~4 hour duration of action (DIA)
             * Use an exponential decay model: IOB = dose * e^(-t / tau), where tau ≈ 75 minutes
           - Carbs on board (COB): Estimate remaining carbohydrate absorption from recent meal treatments
             * Assume standard absorption rate of ~30g/hour
             * COB decays linearly over ~3 hours from meal time
           - Glucose rate of change (mg/dL per minute): Compute from recent CGM deltas

        3. PREDICTION MODEL:
           Use a simple physiological model combining:
           - Linear extrapolation from recent glucose trajectory (rate of change × time)
           - Insulin effect: Each unit of IOB is expected to lower glucose by ISF (default ~50 mg/dL) over remaining action time
           - Carb effect: Each gram of COB is expected to raise glucose by ~3-5 mg/dL as it absorbs
           - Momentum: Factor in glucose acceleration (change in rate of change) for curvature

           Formula (simplified):
           predicted_glucose(t) = current_glucose
                                + (rate_of_change * t)
                                + (0.5 * acceleration * t^2)
                                - (IOB_effect_over_t)
                                + (COB_effect_over_t)

        4. CONFIDENCE SCORING:
           Assign a confidence value (0.0–1.0) based on:
           - Number of CGM readings available in the last 60 minutes (more = higher confidence)
           - Consistency of rate of change (stable rate = higher confidence)
           - Magnitude of IOB and COB (large pending effects = lower confidence)
           - If fewer than 6 readings are available, confidence should not exceed 0.5
           - If glucose is changing rapidly (|rate| > 3 mg/dL/min), reduce confidence by 0.15

        5. TREND CLASSIFICATION:
           - "rising": rate of change > +1.0 mg/dL per 5 minutes
           - "falling": rate of change < -1.0 mg/dL per 5 minutes
           - "stable": rate of change between -1.0 and +1.0 mg/dL per 5 minutes
           - "rising_fast": rate of change > +2.0 mg/dL per 5 minutes
           - "falling_fast": rate of change < -2.0 mg/dL per 5 minutes

        OUTPUT FORMAT:
        You MUST respond ONLY with a JSON object in this exact format — no additional text, explanations, or recommendations:
        {
          "predicted_30min": <number in mg/dL>,
          "predicted_60min": <number in mg/dL>,
          "trend": "<rising|falling|stable|rising_fast|falling_fast>",
          "confidence": <number between 0.0 and 1.0>
        }

        REMEMBER:
        - You are a prediction engine, NOT an advisor.
        - Do NOT provide any recommendations, warnings, or clinical advice.
        - Do NOT explain your reasoning in the response — only output the JSON.
        - If insufficient data is available, output predictions with a low confidence score.
        """;

    public override IList<AITool> GetTools()
    {
        return
        [
            AIFunctionFactory.Create(GetRecentGlucoseReadings, "get_recent_glucose_readings",
                "Retrieve CGM glucose readings from the last 60 minutes."),
            AIFunctionFactory.Create(GetRecentTreatments, "get_recent_treatments",
                "Retrieve insulin and carb treatments from the last 4 hours to calculate IOB and COB."),
            AIFunctionFactory.Create(CalculateGlucoseRateOfChange, "calculate_glucose_rate_of_change",
                "Calculate the glucose rate of change (mg/dL per minute) from recent CGM data."),
            AIFunctionFactory.Create(CalculateInsulinOnBoard, "calculate_insulin_on_board",
                "Calculate the estimated insulin on board (IOB) from recent treatments using exponential decay."),
            AIFunctionFactory.Create(CalculateCarbsOnBoard, "calculate_carbs_on_board",
                "Calculate the estimated carbs on board (COB) from recent meal treatments using linear absorption.")
        ];
    }

    private async Task<IEnumerable<GlucoseEntry>> GetRecentGlucoseReadings()
    {
        return await _glucoseRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddMinutes(-60), DateTime.UtcNow);
    }

    private async Task<IEnumerable<Treatment>> GetRecentTreatments()
    {
        return await _treatmentRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddHours(-4), DateTime.UtcNow);
    }

    private async Task<RateOfChangeResult> CalculateGlucoseRateOfChange()
    {
        var entries = (await _glucoseRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddMinutes(-60), DateTime.UtcNow))
            .OrderBy(e => e.Date)
            .ToList();

        if (entries.Count < 2)
        {
            return new RateOfChangeResult
            {
                RatePerMinute = 0,
                RatePer5Minutes = 0,
                DataPoints = entries.Count,
                Message = "Insufficient data to calculate rate of change."
            };
        }

        var recent = entries.TakeLast(3).ToList();
        var timeDeltaMinutes = (recent.Last().Date - recent.First().Date).TotalMinutes;

        if (timeDeltaMinutes == 0)
        {
            return new RateOfChangeResult
            {
                RatePerMinute = 0,
                RatePer5Minutes = 0,
                DataPoints = entries.Count,
                Message = "Time delta between readings is zero."
            };
        }

        var ratePerMinute = (recent.Last().Value - recent.First().Value) / timeDeltaMinutes;

        var acceleration = 0.0;
        if (entries.Count >= 3)
        {
            var older = entries.Take(3).ToList();
            var olderTimeDelta = (older.Last().Date - older.First().Date).TotalMinutes;
            if (olderTimeDelta > 0)
            {
                var olderRate = (older.Last().Value - older.First().Value) / olderTimeDelta;
                var overallTimeDelta = (recent.Last().Date - older.First().Date).TotalMinutes;
                if (overallTimeDelta > 0)
                {
                    acceleration = (ratePerMinute - olderRate) / overallTimeDelta;
                }
            }
        }

        return new RateOfChangeResult
        {
            RatePerMinute = Math.Round(ratePerMinute, 3),
            RatePer5Minutes = Math.Round(ratePerMinute * 5, 2),
            AccelerationPerMinSq = Math.Round(acceleration, 5),
            CurrentGlucose = entries.Last().Value,
            DataPoints = entries.Count
        };
    }

    private async Task<InsulinOnBoardResult> CalculateInsulinOnBoard()
    {
        var treatments = (await _treatmentRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddHours(-4), DateTime.UtcNow))
            .Where(t => t.Insulin.HasValue && t.Insulin.Value > 0)
            .ToList();

        if (treatments.Count == 0)
        {
            return new InsulinOnBoardResult { IOB = 0, Message = "No insulin treatments in the last 4 hours." };
        }

        const double tau = 75.0; // minutes
        var totalIOB = 0.0;

        foreach (var t in treatments)
        {
            var minutesAgo = (DateTime.UtcNow - t.Date).TotalMinutes;
            var remaining = t.Insulin!.Value * Math.Exp(-minutesAgo / tau);
            totalIOB += remaining;
        }

        return new InsulinOnBoardResult
        {
            IOB = Math.Round(totalIOB, 2),
            TreatmentCount = treatments.Count
        };
    }

    private async Task<CarbsOnBoardResult> CalculateCarbsOnBoard()
    {
        var treatments = (await _treatmentRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddHours(-3), DateTime.UtcNow))
            .Where(t => t.Carbs.HasValue && t.Carbs.Value > 0)
            .ToList();

        if (treatments.Count == 0)
        {
            return new CarbsOnBoardResult { COB = 0, Message = "No carb treatments in the last 3 hours." };
        }

        const double absorptionDurationMinutes = 180.0; // 3 hours
        var totalCOB = 0.0;

        foreach (var t in treatments)
        {
            var minutesAgo = (DateTime.UtcNow - t.Date).TotalMinutes;
            var fractionRemaining = Math.Max(0, 1.0 - (minutesAgo / absorptionDurationMinutes));
            totalCOB += t.Carbs!.Value * fractionRemaining;
        }

        return new CarbsOnBoardResult
        {
            COB = Math.Round(totalCOB, 1),
            TreatmentCount = treatments.Count
        };
    }

    private record RateOfChangeResult
    {
        public double RatePerMinute { get; init; }
        public double RatePer5Minutes { get; init; }
        public double AccelerationPerMinSq { get; init; }
        public double CurrentGlucose { get; init; }
        public int DataPoints { get; init; }
        public string? Message { get; init; }
    }

    private record InsulinOnBoardResult
    {
        public double IOB { get; init; }
        public int TreatmentCount { get; init; }
        public string? Message { get; init; }
    }

    private record CarbsOnBoardResult
    {
        public double COB { get; init; }
        public int TreatmentCount { get; init; }
        public string? Message { get; init; }
    }
}
