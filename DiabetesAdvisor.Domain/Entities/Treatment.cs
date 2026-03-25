using System;
using System.Text.Json.Serialization;

namespace DiabetesAdvisor.Domain.Entities;

public class Treatment
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("insulin")]
    public double? Insulin { get; set; }
    
    [JsonPropertyName("carbs")]
    public double? Carbs { get; set; }
    
    [JsonPropertyName("date")]
    public DateTime Date { get; set; }
    
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
    
    [JsonPropertyName("userId")]
    public string UserId { get; set; } = string.Empty;
}
