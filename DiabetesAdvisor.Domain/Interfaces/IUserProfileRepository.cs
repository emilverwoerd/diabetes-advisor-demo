using DiabetesAdvisor.Domain.Entities;

namespace DiabetesAdvisor.Domain.Interfaces;

public interface IUserProfileRepository
{
    Task SaveAsync(UserProfile profile);
    Task<UserProfile?> GetLatestAsync(string userId);

    Task DeleteAllAsync(string userId);
}
