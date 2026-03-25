using System;
using System.Text.Json.Serialization;

namespace DiabetesAdvisor.Infrastructure.Nightscout.Dtos;

public class NightscoutTreatmentDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("insulin")]
    public double? Insulin { get; set; }

    [JsonPropertyName("carbs")]
    public double? Carbs { get; set; }

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
}
