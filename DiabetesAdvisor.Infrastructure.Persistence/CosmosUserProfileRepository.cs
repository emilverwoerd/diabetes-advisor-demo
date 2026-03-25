using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;

namespace DiabetesAdvisor.Infrastructure.Persistence;

public class CosmosUserProfileRepository : IUserProfileRepository
{
    private readonly Container _container;
    private readonly CosmosLinqSerializerOptions _linqSerializerOptions = new()
    {
        PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
    };

    public CosmosUserProfileRepository(CosmosClient cosmosClient, string databaseName)
    {
        _container = cosmosClient.GetContainer(databaseName, "profiles");
    }

    public async Task SaveAsync(UserProfile profile)
    {
        await _container.UpsertItemAsync(profile, new PartitionKey(profile.UserId));
    }

    public async Task<UserProfile?> GetLatestAsync(string userId)
    {
        // Assuming one profile per user for now, or we just get the one with that ID
        // If we want history, we'd need a date field. For now, just get by ID.
        try
        {
            var query = _container.GetItemLinqQueryable<UserProfile>(linqSerializerOptions: _linqSerializerOptions)
                .Where(p => p.UserId == userId)
                .ToFeedIterator();

            while (query.HasMoreResults)
            {
                var response = await query.ReadNextAsync();
                return response.FirstOrDefault();
            }
            return null;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DeleteAllAsync(string userId)
    {
        await _container.DeleteAllItemsByPartitionKeyStreamAsync(new PartitionKey(userId));
    }
}
