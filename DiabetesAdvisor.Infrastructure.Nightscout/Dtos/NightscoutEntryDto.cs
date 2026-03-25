using System.Text.Json.Serialization;

namespace DiabetesAdvisor.Infrastructure.Nightscout.Dtos;

public class NightscoutEntryDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("sgv")]
    public double Sgv { get; set; }

    [JsonPropertyName("created_at")]
    public string DateString { get; set; }

    [JsonPropertyName("date")]
    public long Date { get; set; }

    [JsonPropertyName("direction")]
    public string Direction { get; set; } = string.Empty;
}
