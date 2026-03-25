using DiabetesAdvisor.Infrastructure.Nightscout.Dtos;
using Refit;

namespace DiabetesAdvisor.Infrastructure.Nightscout;

public interface INightscoutApi
{
    [Get("/api/v1/entries.json")]
    Task<List<NightscoutEntryDto>> GetEntriesAsync([AliasAs("count")] int count = 100);

    [Get("/api/v1/treatments.json")]
    Task<List<NightscoutTreatmentDto>> GetTreatmentsAsync([AliasAs("count")] int count = 100);

    [Get("/api/v1/profile.json")]
    Task<List<NightscoutProfileDto>> GetProfileAsync();
}
