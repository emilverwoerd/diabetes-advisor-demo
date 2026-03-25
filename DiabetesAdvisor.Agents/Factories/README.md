# Specialized AI Agent Factories

This document describes the two specialized AI agent factories for diabetes management analysis.

## Agent Factories

### 1. GlucosePatternAgentFactory

**Purpose**: Analyzes glucose patterns, trends, and glycemic variability.

**Key Features**:
- Time-in-range (TIR), time-above-range (TAR), and time-below-range (TBR) calculations
- Hypoglycemia and hyperglycemia episode detection
- Trend direction analysis and pattern recognition
- Risk assessment for hypo/hyperglycemia
- Statistical analysis (mean, standard deviation, coefficient of variation)

**AI Tools Provided**:
- `get_glucose_range`: Retrieve glucose entries for a date range
- `get_latest_glucose`: Get the most recent glucose reading
- `calculate_glucose_statistics`: Compute comprehensive statistics including TIR metrics

**Clinical Guidelines Built-in**:
- Target range: 70-180 mg/dL (3.9-10.0 mmol/L)
- Hypoglycemia alert: <70 mg/dL
- Severe hypoglycemia: <54 mg/dL
- Hyperglycemia alert: >180 mg/dL
- Optimal TIR: >70%, TAR: <25%, TBR: <4%

### 2. TreatmentOptimizationAgentFactory

**Purpose**: Analyzes treatment effectiveness and insulin therapy optimization.

**Key Features**:
- Insulin Sensitivity Factor (ISF) analysis
- Insulin-to-Carb Ratio (ICR) evaluation
- Basal rate assessment
- Total daily insulin dose (TDD) calculations
- Treatment pattern analysis
- Glucose-treatment correlation

**AI Tools Provided**:
- `get_treatments`: Retrieve treatment records for a date range
- `get_user_profile`: Get user's pump settings (basal rates, ISF, ICR)
- `analyze_treatment_effectiveness`: Analyze correction dose outcomes
- `calculate_insulin_statistics`: Compute insulin usage statistics and estimated ratios

**Clinical Formulas Built-in**:
- ISF estimation: 1700 rule (1700 ÷ TDD)
- ICR estimation: 450 rule (450 ÷ TDD)
- Basal/Bolus ratio analysis (typically 40-50% basal)

## Usage Example

```csharp
// Create the factories (require repository dependencies)
var glucoseFactory = new GlucosePatternAgentFactory(glucoseRepository);
var treatmentFactory = new TreatmentOptimizationAgentFactory(
    treatmentRepository, 
    userProfileRepository, 
    glucoseRepository);

// Create agents from the factories
var glucoseAgent = glucoseFactory.CreateAIAgent(chatClient);
var treatmentAgent = treatmentFactory.CreateAIAgent(chatClient);

// Use the agents
var glucoseResponse = await glucoseAgent.RunAsync(
    "Analyze my glucose patterns over the last 24 hours and identify any concerning trends.");

var treatmentResponse = await treatmentAgent.RunAsync(
    "Evaluate if my insulin sensitivity factor is appropriate based on recent correction doses.");
```

## Integration with DependencyInjection

To register these factories and agents in your DI container:

```csharp
public static IServiceCollection AddSpecializedAgents(
    this IServiceCollection services, 
    IConfiguration configuration)
{
    // Register the factories
    services.AddSingleton<GlucosePatternAgentFactory>();
    services.AddSingleton<TreatmentOptimizationAgentFactory>();
    
    // Optionally register the created agents as singletons
    services.AddSingleton(sp =>
    {
        var factory = sp.GetRequiredService<GlucosePatternAgentFactory>();
        var chatClient = sp.GetRequiredService<IChatClient>();
        return factory.CreateAIAgent(chatClient);
    });
    
    services.AddSingleton(sp =>
    {
        var factory = sp.GetRequiredService<TreatmentOptimizationAgentFactory>();
        var chatClient = sp.GetRequiredService<IChatClient>();
        return factory.CreateAIAgent(chatClient);
    });
    
    return services;
}
```

## Safety Considerations

Both agents are designed with safety as the top priority:

1. **Conservative Recommendations**: All optimization suggestions emphasize gradual changes (10-20% at most)
2. **Healthcare Provider Consultation**: Agents always recommend professional medical oversight
3. **Hypoglycemia Prevention**: Prioritized over tight glucose control
4. **Data Sufficiency Warnings**: Acknowledge when insufficient data exists for reliable recommendations
5. **Confidence Levels**: State certainty when making suggestions

## Detailed Instructions

Each agent has comprehensive instructions that guide the AI to:
- Follow evidence-based clinical guidelines
- Use proper medical terminology
- Quantify findings with specific metrics
- Provide actionable, not just descriptive, insights
- Consider confounding factors (exercise, stress, illness, etc.)
- Recognize patterns requiring immediate medical attention

These instructions ensure consistent, clinically-appropriate responses from the AI agents.
