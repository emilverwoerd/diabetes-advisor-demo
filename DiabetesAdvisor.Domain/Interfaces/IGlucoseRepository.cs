using DiabetesAdvisor.Domain.Entities;

namespace DiabetesAdvisor.Domain.Interfaces;

public interface IGlucoseRepository
{
    Task AddAsync(GlucoseEntry entry);
    Task AddRangeAsync(IEnumerable<GlucoseEntry> entries);
    Task<IEnumerable<GlucoseEntry>> GetRangeAsync(string userId, DateTime start, DateTime end);
    Task<GlucoseEntry?> GetLatestAsync(string userId);
    Task DeleteAllAsync(string userId);
}
