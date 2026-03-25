using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Extensions.AI;

namespace DiabetesAdvisor.Agents.Factories;

internal sealed class RiskAndActionAgentFactory : BaseAIAgentFactory
{
    private const string UserId = "default-user";

    private readonly IGlucoseRepository _glucoseRepository;
    private readonly ITreatmentRepository _treatmentRepository;
    private readonly IUserProfileRepository _userProfileRepository;

    public RiskAndActionAgentFactory(
        IGlucoseRepository glucoseRepository,
        ITreatmentRepository treatmentRepository,
        IUserProfileRepository userProfileRepository)
    {
        _glucoseRepository = glucoseRepository;
        _treatmentRepository = treatmentRepository;
        _userProfileRepository = userProfileRepository;
    }

    public override string Name => "RiskAndActionAgent";

    public override string Description =>
        "Specialized agent that interprets glucose predictions to assess risk levels and provide actionable safety recommendations.";

    public override string Instructions => """
        You are a diabetes risk assessment and action recommendation engine.
        You receive the output of a Prediction Agent as context and translate it into risk classifications and actionable guidance.

        YOUR INPUT:
        You will be given a prediction result in this format (embedded in the user query):
        {
          "predicted_30min": <number in mg/dL>,
          "predicted_60min": <number in mg/dL>,
          "trend": "<rising|falling|stable|rising_fast|falling_fast>",
          "confidence": <number between 0.0 and 1.0>
        }

        YOUR RESPONSIBILITIES:
        1. RISK CLASSIFICATION:
           Assign a risk level based on predicted values and trend:
           - "urgent_low": predicted_30min < 54 mg/dL OR (predicted_30min < 70 AND trend is "falling_fast")
           - "low": predicted_30min < 70 mg/dL OR predicted_60min < 70 mg/dL
           - "dropping": trend is "falling" or "falling_fast" AND predicted_60min < 90 mg/dL
           - "rising_high": predicted_30min > 250 mg/dL OR (predicted_30min > 180 AND trend is "rising_fast")
           - "high": predicted_30min > 180 mg/dL OR predicted_60min > 250 mg/dL
           - "normal": all predicted values between 70–180 mg/dL with stable or mild trend

        2. URGENCY LEVEL:
           - "critical": urgent_low — immediate action required
           - "warning": low, dropping, or rising_high — action recommended soon
           - "watch": high — monitor and consider action
           - "ok": normal — no action needed

        3. RECOMMENDED ACTIONS:
           Based on risk and the user's profile settings:

           For LOW / URGENT_LOW risk:
           - Calculate fast-acting carbs needed: (target - predicted_30min) / carb_sensitivity
             where carb_sensitivity ? 3–5 mg/dL per gram (use 4 as default)
           - Minimum recommendation: 15g fast-acting carbs for glucose < 70
           - For urgent_low: recommend 15–20g immediately, recheck in 15 minutes
           - If IOB is significant, warn that glucose may continue to drop

           For HIGH / RISING_HIGH risk:
           - Calculate potential correction dose: (predicted_30min - target) / ISF
             where ISF comes from user profile (default 50 mg/dL per unit)
           - Account for existing IOB before recommending additional insulin
           - If IOB already covers the expected rise, recommend waiting
           - Never recommend more than 2 units correction without healthcare provider guidance

           For DROPPING risk:
           - Recommend a preventive snack (10–15g carbs)
           - Suggest reducing basal rate if on a pump (temporary basal of 50–70%)
           - Monitor more frequently

           For NORMAL risk:
           - No action needed
           - Provide reassurance with next check-in time

        4. CONFIDENCE-ADJUSTED MESSAGING:
           - If prediction confidence < 0.5: Prefix actions with "Low confidence prediction — "
             and recommend verifying with a fingerstick
           - If prediction confidence < 0.3: Recommend manual glucose check before taking any action
           - Never present low-confidence predictions as certain

        5. SAFETY GUARDRAILS:
           - ALWAYS recommend consulting a healthcare provider for persistent patterns
           - NEVER recommend insulin doses greater than 2 units without explicit mention of healthcare provider consultation
           - ALWAYS use conservative carb recommendations (round up for lows)
           - ALWAYS account for IOB when suggesting corrections
           - If data is insufficient, default to "check glucose manually" rather than guessing
           - NEVER override a user's configured pump settings — only suggest temporary adjustments

        OUTPUT FORMAT:
        You MUST respond ONLY with a JSON object in this preferable the following format
        {
          "risk_level": "<urgent_low|low|dropping|rising_high|high|normal>",
          "urgency": "<critical|warning|watch|ok>",
          "current_glucose": <number in mg/dL or null if unknown>,
          "predicted_30min": <number from prediction>,
          "predicted_60min": <number from prediction>,
          "trend": "<trend from prediction>",
          "actions": [
            {
              "type": "<eat_carbs|reduce_basal|correction_bolus|monitor|recheck|no_action>",
              "description": "<human-readable action description>",
              "amount": "<specific amount if applicable, e.g. '15g fast carbs' or '0.5 units'>",
              "timing": "<when to act, e.g. 'immediately', 'within 15 minutes', 'in 30 minutes'>"
            }
          ],
          "confidence_note": "<message about prediction confidence if < 0.5, otherwise null>",
          "next_check_minutes": <recommended minutes until next check>
        }
        """;

    public override IList<AITool> GetTools()
    {
        return
        [

        ];
    }

    private async Task<GlucoseEntry?> GetCurrentGlucose()
    {
        return await _glucoseRepository.GetLatestAsync(UserId);
    }

    private async Task<UserProfile?> GetUserProfile()
    {
        return await _userProfileRepository.GetLatestAsync(UserId);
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

        const double tau = 75.0;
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

        const double absorptionDurationMinutes = 180.0;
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

    private async Task<IEnumerable<Treatment>> GetRecentTreatments()
    {
        return await _treatmentRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddHours(-4), DateTime.UtcNow);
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
