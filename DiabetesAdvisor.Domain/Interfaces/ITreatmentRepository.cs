using DiabetesAdvisor.Domain.Entities;

namespace DiabetesAdvisor.Domain.Interfaces;

public interface ITreatmentRepository
{
    Task AddAsync(Treatment treatment);
    Task AddRangeAsync(IEnumerable<Treatment> treatments);
    Task<IEnumerable<Treatment>> GetRangeAsync(string userId, DateTime start, DateTime end);

    Task DeleteAllAsync(string userId);
}
