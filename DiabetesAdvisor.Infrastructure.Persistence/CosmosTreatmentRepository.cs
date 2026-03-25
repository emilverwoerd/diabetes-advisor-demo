using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;

namespace DiabetesAdvisor.Infrastructure.Persistence;

public class CosmosTreatmentRepository : ITreatmentRepository
{
    private readonly Container _container;
    private readonly CosmosLinqSerializerOptions _linqSerializerOptions = new()
    {
        PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
    };

    public CosmosTreatmentRepository(CosmosClient cosmosClient, string databaseName)
    {
        _container = cosmosClient.GetContainer(databaseName, "treatments");
    }

    public async Task AddAsync(Treatment treatment)
    {
        await _container.CreateItemAsync(treatment, new PartitionKey(treatment.UserId));
    }

    public async Task AddRangeAsync(IEnumerable<Treatment> treatments)
    {
        var tasks = new List<Task>();
        foreach (var treatment in treatments)
        {
            tasks.Add(_container.UpsertItemAsync(treatment, new PartitionKey(treatment.UserId)));
        }
        await Task.WhenAll(tasks);
    }

    public async Task<IEnumerable<Treatment>> GetRangeAsync(string userId, DateTime start, DateTime end)
    {
        var query = _container.GetItemLinqQueryable<Treatment>(linqSerializerOptions: _linqSerializerOptions)
            .Where(t => t.UserId == userId && t.Date >= start && t.Date <= end)
            .ToFeedIterator();

        var results = new List<Treatment>();
        while (query.HasMoreResults)
        {
            var response = await query.ReadNextAsync();
            results.AddRange(response);
        }
        return results;
    }

    public async Task DeleteAllAsync(string userId)
    {
        await _container.DeleteAllItemsByPartitionKeyStreamAsync(new PartitionKey(userId));
    }
}
