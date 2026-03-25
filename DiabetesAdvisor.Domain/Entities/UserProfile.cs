using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DiabetesAdvisor.Domain.Entities;

public class UserProfile
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("userId")]
    public string UserId { get; set; } = string.Empty;
    
    [JsonPropertyName("basalRates")]
    public List<TimeValue> BasalRates { get; set; } = new();
    
    [JsonPropertyName("sensitivity")]
    public List<TimeValue> Sensitivity { get; set; } = new(); // ISF
    
    [JsonPropertyName("carbRatio")]
    public List<TimeValue> CarbRatio { get; set; } = new(); // ICR
    
    [JsonPropertyName("timeZone")]
    public string TimeZone { get; set; } = string.Empty;
}

public class TimeValue
{
    [JsonPropertyName("time")]
    public string Time { get; set; } = string.Empty; // HH:mm
    
    [JsonPropertyName("value")]
    public double Value { get; set; }
    
    [JsonPropertyName("timeAsSeconds")]
    public long TimeAsSeconds { get; set; } // Seconds from midnight
}
