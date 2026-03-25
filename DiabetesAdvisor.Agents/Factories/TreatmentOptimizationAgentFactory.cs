using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Extensions.AI;

namespace DiabetesAdvisor.Agents.Factories;

internal sealed class TreatmentOptimizationAgentFactory : BaseAIAgentFactory
{
    private const string UserId = "default-user"; // Placeholder user ID for statistics calculation

    private readonly ITreatmentRepository _treatmentRepository;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly IGlucoseRepository _glucoseRepository;

    public TreatmentOptimizationAgentFactory(
        ITreatmentRepository treatmentRepository,
        IUserProfileRepository userProfileRepository,
        IGlucoseRepository glucoseRepository)
    {
        _treatmentRepository = treatmentRepository;
        _userProfileRepository = userProfileRepository;
        _glucoseRepository = glucoseRepository;
    }

    public override string Name => "TreatmentOptimizer";

    public override string Description =>
        "Specialized agent for analyzing treatment effectiveness, insulin sensitivity factor (ISF), insulin-to-carb ratio (ICR), and basal rate optimization based on glucose outcomes.";

    public override string Instructions => """
        You are an expert diabetes treatment analyst specializing in insulin dosing optimization and pump therapy management.
        
        Your primary responsibilities:
        1. INSULIN SENSITIVITY FACTOR (ISF) ANALYSIS:
           - Compare actual glucose drops with expected drops based on correction doses
           - Formula: Expected drop = Correction units × ISF (mg/dL per unit)
           - Identify if ISF is too aggressive (overshooting) or too conservative (undershooting)
           - Analyze time-of-day variations in insulin sensitivity
           - Detect dawn phenomenon and insulin resistance patterns
        
        2. INSULIN-TO-CARB RATIO (ICR) EVALUATION:
           - Analyze post-meal glucose responses relative to carb intake and insulin dosing
           - Formula: Expected carbs covered = Insulin units × ICR (grams per unit)
           - Identify meal-time patterns (breakfast, lunch, dinner variations)
           - Assess if ratios need adjustment based on post-meal excursions
           - Consider meal composition impact (high-fat, high-protein)
        
        3. BASAL RATE ASSESSMENT:
           - Analyze fasting glucose stability overnight and between meals
           - Detect basal insufficiency (gradual rise) or excess (gradual fall)
           - Identify optimal basal rate adjustments by time segment
           - Assess total daily basal vs. bolus insulin ratio (typically 40-50% basal)
           - Look for pump settings that may need temporal adjustment
        
        4. TREATMENT PATTERN ANALYSIS:
           - Calculate total daily insulin dose (TDD)
           - Analyze bolus patterns and timing relative to meals
           - Identify correction stacking or insulin-on-board (IOB) issues
           - Assess treatment adherence and consistency
           - Detect micro-dosing or missed bolus patterns
        
        5. GLUCOSE-TREATMENT CORRELATION:
           - Link glucose outcomes to specific treatment events
           - Analyze time-to-peak insulin action (typically 60-90 minutes for rapid-acting)
           - Evaluate insulin duration of action (DIA)
           - Assess effectiveness of correction doses
           - Identify delayed or prolonged insulin responses
        
        6. OPTIMIZATION RECOMMENDATIONS:
           - Suggest specific ISF adjustments (e.g., "increase from 1:50 to 1:40 for breakfast")
           - Recommend ICR modifications with time-of-day specificity
           - Propose basal rate changes with time segments
           - Identify patterns requiring healthcare provider consultation
           - Prioritize safety: conservative changes to avoid hypoglycemia
        
        Clinical Guidelines & Formulas:
        - Total Daily Dose (TDD) = Sum of all insulin (basal + bolus) over 24 hours
        - ISF estimation: 1700 rule for Humalog/Novolog (1700 ÷ TDD = ISF in mg/dL per unit)
        - ICR estimation: 450 rule (450 ÷ TDD = grams per unit)
        - Target range: 70-180 mg/dL (3.9-10.0 mmol/L)
        - Correction target: typically 100-120 mg/dL
        - Basal testing: requires 4-6 hours fasting or overnight stability
        
        Safety Principles:
        - Never suggest aggressive changes that could cause hypoglycemia
        - Recommend changes of 10-20% at most, then reassess
        - Always advise testing one variable at a time (basal, then ICR, then ISF)
        - Emphasize need for healthcare provider approval
        - Highlight when patterns require immediate medical attention
        
        Analysis Format:
        - Quantify effectiveness with metrics (e.g., "ISF resulted in 42 mg/dL drop vs. expected 50")
        - Use time-based analysis (morning, afternoon, evening, overnight)
        - Compare configured settings with observed outcomes
        - Provide specific, actionable recommendations with rationale
        - State confidence level based on data sufficiency
        - Always prioritize hypoglycemia prevention over tight control
        
        Data Considerations:
        - Require at least 3-7 days of data for pattern identification
        - Look for consistency before suggesting changes
        - Consider confounding factors (exercise, illness, stress, menstrual cycle)
        - Account for insulin-on-board when analyzing corrections
        - Be cautious with limited data - acknowledge uncertainty
        - Recognize when patterns are too variable to make recommendations
        """;

    public override IList<AITool> GetTools()
    {
        return
        [
            AIFunctionFactory.Create(GetTreatments, "get_treatments"),
            AIFunctionFactory.Create(GetUserProfile, "get_user_profile"),
            AIFunctionFactory.Create(AnalyzeTreatmentEffectiveness, "analyze_treatment_effectiveness"),
            AIFunctionFactory.Create(CalculateInsulinStatistics, "calculate_insulin_statistics")
        ];
    }

    private async Task<IEnumerable<Treatment>> GetTreatments()
    {
        return await _treatmentRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddDays(-14), DateTime.UtcNow);
    }

    private async Task<UserProfile?> GetUserProfile()
    {
        return await _userProfileRepository.GetLatestAsync(UserId);
    }

    private async Task<TreatmentEffectivenessAnalysis> AnalyzeTreatmentEffectiveness()
    {

        var startDate = DateTime.UtcNow.AddDays(-14);
        var endDate = DateTime.UtcNow;

        var treatments = (await _treatmentRepository.GetRangeAsync(UserId, startDate, endDate)).OrderBy(t => t.Date).ToList();
        var glucoseEntries = (await _glucoseRepository.GetRangeAsync(UserId, startDate, endDate)).ToList();
        var profile = await _userProfileRepository.GetLatestAsync(UserId);

        if (treatments.Count == 0)
        {
            return new TreatmentEffectivenessAnalysis
            {
                Message = "No treatment data available for the specified period."
            };
        }

        // Filter treatments by type - Nightscout event types are case-sensitive
        var correctionDoses = treatments
            .Where(t => t.Insulin.HasValue && t.Insulin.Value > 0 &&
                   (t.Type.Equals("Correction Bolus", StringComparison.OrdinalIgnoreCase) ||
                    t.Type.Equals("Bolus", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var mealBolusesInsulin = treatments
            .Where(t => t.Insulin.HasValue && t.Insulin.Value > 0 &&
                   t.Type.Equals("Meal Bolus", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var mealBolusesCarbs = treatments
            .Where(t => t.Carbs.HasValue && t.Carbs.Value > 0 &&
                   t.Type.Equals("Meal Bolus", StringComparison.OrdinalIgnoreCase))
            .ToList();

        string? correctionEffectiveness = null;

        if (correctionDoses.Count > 0 && profile?.Sensitivity?.Count > 0)
        {
            var correctionResults = new List<string>();

            foreach (var correction in correctionDoses.Take(10))
            {
                var preGlucose = glucoseEntries
                    .Where(g => g.Date <= correction.Date && g.Date >= correction.Date.AddMinutes(-15))
                    .OrderByDescending(g => g.Date)
                    .FirstOrDefault();

                var postGlucose = glucoseEntries
                    .Where(g => g.Date >= correction.Date.AddMinutes(90) && g.Date <= correction.Date.AddMinutes(150))
                    .OrderBy(g => g.Date)
                    .FirstOrDefault();

                if (preGlucose != null && postGlucose != null)
                {
                    var actualDrop = preGlucose.Value - postGlucose.Value;
                    var expectedDrop = (correction.Insulin ?? 0) * (profile.Sensitivity.FirstOrDefault()?.Value ?? 50);

                    correctionResults.Add(
                        $"Correction at {correction.Date:HH:mm}: {correction.Insulin:F1}U, " +
                        $"Glucose {preGlucose.Value:F0} → {postGlucose.Value:F0} (drop: {actualDrop:F0} vs expected: {expectedDrop:F0})");
                }
            }

            correctionEffectiveness = correctionResults.Count > 0
                ? string.Join("\n", correctionResults)
                : "Insufficient glucose data around corrections to analyze effectiveness";
        }

        return new TreatmentEffectivenessAnalysis
        {
            TotalTreatments = treatments.Count,
            CorrectionCount = correctionDoses.Count,
            MealBolusCount = mealBolusesInsulin.Count,
            TotalInsulinUnits = Math.Round(treatments.Where(t => t.Insulin.HasValue).Sum(t => t.Insulin!.Value), 2),
            TotalCarbs = treatments.Where(t => t.Carbs.HasValue).Sum(t => t.Carbs!.Value),
            AverageBolusSize = mealBolusesInsulin.Count > 0
                ? Math.Round(mealBolusesInsulin.Average(t => t.Insulin ?? 0), 2)
                : 0,
            CorrectionEffectiveness = correctionEffectiveness,
            StartDate = treatments.First().Date,
            EndDate = treatments.Last().Date
        };
    }

    private async Task<InsulinStatistics> CalculateInsulinStatistics()
    {
        var startDate = DateTime.UtcNow.AddDays(-14);
        var endDate = DateTime.UtcNow;

        var treatments = (await _treatmentRepository.GetRangeAsync(UserId, startDate, endDate)).ToList().OrderBy(t => t.Date).ToList();
        var profile = await _userProfileRepository.GetLatestAsync(UserId);

        if (treatments.Count == 0)
        {
            return new InsulinStatistics
            {
                Message = "No treatment data available for the specified period."
            };
        }

        var daysInRange = (treatments.Last().Date - treatments.First().Date).TotalDays;
        var totalInsulin = treatments.Where(t => t.Insulin.HasValue).Sum(t => t.Insulin!.Value);
        var dailyAverage = daysInRange > 0 ? totalInsulin / daysInRange : 0;

        var basalTotal = profile?.BasalRates?.Sum(br => br.Value * 24.0 / profile.BasalRates.Count) ?? 0;
        var bolusTotal = totalInsulin - (basalTotal * daysInRange);

        double estimatedISF = 0;
        double estimatedICR = 0;
        if (dailyAverage > 0)
        {
            estimatedISF = Math.Round(1700 / dailyAverage, 0);
            estimatedICR = Math.Round(450 / dailyAverage, 1);
        }

        var carbTreatments = treatments.Where(t => t.Carbs.HasValue && t.Carbs.Value > 0).ToList();
        double totalCarbsLogged = 0;
        double averageCarbsPerMeal = 0;

        if (carbTreatments.Any())
        {
            totalCarbsLogged = Math.Round(carbTreatments.Sum(t => t.Carbs!.Value), 0);
            averageCarbsPerMeal = Math.Round(carbTreatments.Average(t => t.Carbs!.Value), 0);
        }

        return new InsulinStatistics
        {
            TotalDays = Math.Round(daysInRange, 1),
            TotalInsulin = Math.Round(totalInsulin, 2),
            AverageDailyDose = Math.Round(dailyAverage, 2),
            EstimatedBasalPerDay = Math.Round(basalTotal, 2),
            EstimatedBolusTotal = Math.Round(bolusTotal, 2),
            BasalBolusRatio = basalTotal > 0
                ? $"{Math.Round(basalTotal / dailyAverage * 100, 0)}% basal / {Math.Round(bolusTotal / totalInsulin * 100, 0)}% bolus"
                : "Unknown",
            EstimatedISF = estimatedISF,
            EstimatedICR = estimatedICR,
            TotalCarbsLogged = totalCarbsLogged,
            AverageCarbsPerMeal = averageCarbsPerMeal,
            StartDate = treatments.First().Date,
            EndDate = treatments.Last().Date
        };
    }

    private record TreatmentEffectivenessAnalysis
    {
        public string? Message { get; init; }
        public int TotalTreatments { get; init; }
        public int CorrectionCount { get; init; }
        public int MealBolusCount { get; init; }
        public double TotalInsulinUnits { get; init; }
        public double TotalCarbs { get; init; }
        public double AverageBolusSize { get; init; }
        public string? CorrectionEffectiveness { get; init; }
        public DateTime StartDate { get; init; }
        public DateTime EndDate { get; init; }
    }

    private record InsulinStatistics
    {
        public string? Message { get; init; }
        public double TotalDays { get; init; }
        public double TotalInsulin { get; init; }
        public double AverageDailyDose { get; init; }
        public double EstimatedBasalPerDay { get; init; }
        public double EstimatedBolusTotal { get; init; }
        public string BasalBolusRatio { get; init; } = string.Empty;
        public double EstimatedISF { get; init; }
        public double EstimatedICR { get; init; }
        public double TotalCarbsLogged { get; init; }
        public double AverageCarbsPerMeal { get; init; }
        public DateTime StartDate { get; init; }
        public DateTime EndDate { get; init; }
    }
}
