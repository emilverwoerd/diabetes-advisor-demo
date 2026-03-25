using System.Reflection;
using System.Text.Json;
using DiabetesAdvisor.Infrastructure.Nightscout.Dtos;
using Refit;

namespace DiabetesAdvisor.Infrastructure.Nightscout;

internal class FakeNightscoutApi : INightscoutApi
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<List<NightscoutEntryDto>> GetEntriesAsync([AliasAs("count")] int count = 100)
    {
        var entries = await LoadMockDataAsync<List<NightscoutEntryDto>>("entries.json");
        return entries.Take(count).ToList();
    }

    public async Task<List<NightscoutProfileDto>> GetProfileAsync()
    {
        return await LoadMockDataAsync<List<NightscoutProfileDto>>("profile.json");
    }

    public async Task<List<NightscoutTreatmentDto>> GetTreatmentsAsync([AliasAs("count")] int count = 100)
    {
        var treatments = await LoadMockDataAsync<List<NightscoutTreatmentDto>>("treatments.json");
        return treatments.Take(count).ToList();
    }

    private static async Task<T> LoadMockDataAsync<T>(string fileName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = $"DiabetesAdvisor.Infrastructure.Nightscout.Mocks.{fileName}";

        await using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");

        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions)
            ?? throw new InvalidOperationException($"Failed to deserialize mock data from '{fileName}'.");
    }
}
