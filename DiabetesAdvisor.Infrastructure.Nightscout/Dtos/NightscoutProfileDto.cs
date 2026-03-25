using System.Text.Json.Serialization;

namespace DiabetesAdvisor.Infrastructure.Nightscout.Dtos;

public class NightscoutProfileDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("defaultProfile")]
    public string DefaultProfile { get; set; } = string.Empty;

    [JsonPropertyName("store")]
    public Dictionary<string, NightscoutProfileStoreDto> Store { get; set; } = new();
}

public class NightscoutProfileStoreDto
{
    [JsonPropertyName("basal")]
    public List<NightscoutTimeValueDto> Basal { get; set; } = new();

    [JsonPropertyName("carbratio")]
    public List<NightscoutTimeValueDto> CarbRatio { get; set; } = new();

    [JsonPropertyName("sens")]
    public List<NightscoutTimeValueDto> Sensitivity { get; set; } = new();

    [JsonPropertyName("timezone")]
    public string TimeZone { get; set; } = string.Empty;
}

public class NightscoutTimeValueDto
{
    [JsonPropertyName("time")]
    public string Time { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public double Value { get; set; } = 0; // Nightscout often sends these as strings

    [JsonPropertyName("timeAsSeconds")]
    public long TimeAsSeconds { get; set; }
}
