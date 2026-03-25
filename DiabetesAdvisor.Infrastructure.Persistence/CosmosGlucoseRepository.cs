using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;

namespace DiabetesAdvisor.Infrastructure.Persistence;

public class CosmosGlucoseRepository : IGlucoseRepository
{
    private readonly Container _container;
    private readonly CosmosLinqSerializerOptions _linqSerializerOptions = new()
    {
        PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
    };

    public CosmosGlucoseRepository(CosmosClient cosmosClient, string databaseName)
    {
        _container = cosmosClient.GetContainer(databaseName, "entries");
    }

    public async Task AddAsync(GlucoseEntry entry)
    {
        await _container.CreateItemAsync(entry, new PartitionKey(entry.UserId));
    }

    public async Task AddRangeAsync(IEnumerable<GlucoseEntry> entries)
    {
        // Cosmos DB Bulk support is enabled by default in the client if configured, 
        // but here we can just loop or use a transactional batch if partition key is same.
        // For simplicity in this sample, we'll loop. In production, use Bulk execution.
        var tasks = new List<Task>();
        foreach (var entry in entries)
        {
            tasks.Add(_container.UpsertItemAsync(entry, new PartitionKey(entry.UserId)));
        }
        await Task.WhenAll(tasks);
    }

    public async Task<IEnumerable<GlucoseEntry>> GetRangeAsync(string userId, DateTime start, DateTime end)
    {
        var query = _container.GetItemLinqQueryable<GlucoseEntry>(linqSerializerOptions: _linqSerializerOptions)
            .Where(e => e.UserId == userId && e.Date >= start && e.Date <= end)
            .ToFeedIterator();

        var results = new List<GlucoseEntry>();
        while (query.HasMoreResults)
        {
            var response = await query.ReadNextAsync();
            results.AddRange(response);
        }
        return results;
    }

    public async Task<GlucoseEntry?> GetLatestAsync(string userId)
    {
        var query = _container.GetItemLinqQueryable<GlucoseEntry>(linqSerializerOptions: _linqSerializerOptions)
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.Date)
            .Take(1)
            .ToFeedIterator();

        while (query.HasMoreResults)
        {
            var response = await query.ReadNextAsync();
            return response.FirstOrDefault();
        }
        return null;
    }

    public async Task DeleteAllAsync(string userId)
    {
        await _container.DeleteAllItemsByPartitionKeyStreamAsync(new PartitionKey(userId));
    }
}
