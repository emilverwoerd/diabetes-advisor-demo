using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using DiabetesAdvisor.Infrastructure.Nightscout;

namespace DiabetesAdvisor.Infrastructure.SyncService;

public class Worker(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<Worker> logger) : BackgroundService
{
    private const int SyncIntervalMinutes = 15;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Sync Worker running at: {time}", DateTimeOffset.Now);

            try
            {
                using var scope = serviceScopeFactory.CreateScope();
                var nightscoutApi = scope.ServiceProvider.GetRequiredService<INightscoutApi>();
                var glucoseRepo = scope.ServiceProvider.GetRequiredService<IGlucoseRepository>();
                var treatmentRepo = scope.ServiceProvider.GetRequiredService<ITreatmentRepository>();
                var profileRepo = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();

                // TODO: Get UserId from configuration or assume single user for now
                string userId = "default-user";

                await SyncGlucoseAsync(nightscoutApi, glucoseRepo, userId);
                await SyncTreatmentsAsync(nightscoutApi, treatmentRepo, userId);
                await SyncProfileAsync(nightscoutApi, profileRepo, userId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred during Nightscout sync.");
            }

            await Task.Delay(TimeSpan.FromMinutes(SyncIntervalMinutes), stoppingToken);
        }
    }

    private async Task SyncGlucoseAsync(INightscoutApi api, IGlucoseRepository repo, string userId)
    {
        logger.LogInformation("Syncing Glucose entries...");
        var entries = await api.GetEntriesAsync(count: 288 * 140); // Approx 24 hours

        var entities = entries.Select(e => new GlucoseEntry
        {
            Id = e.Id, // Use Nightscout ID to avoid dupes if we check existence
            UserId = userId,
            Value = e.Sgv,
            ValueMmol = e.Sgv / 18.0,
            Date = DateTimeOffset.FromUnixTimeMilliseconds(e.Date).DateTime,
            Trend = e.Direction
        });

        // Naive implementation: Try to add all. 
        // Cosmos repo should handle upserts or we should check existence.
        // Our repo uses UpsertItemAsync in AddRangeAsync loop, so it's safe.
        //await repo.DeleteAllAsync(userId); // Clear existing for simplicity
        await repo.AddRangeAsync(entities);
        logger.LogInformation("Synced {Count} glucose entries.", entries.Count);
    }

    private async Task SyncTreatmentsAsync(INightscoutApi api, ITreatmentRepository repo, string userId)
    {
        logger.LogInformation("Syncing Treatments...");
        var treatments = await api.GetTreatmentsAsync(count: 50 * 140);

        var entities = treatments.Select(t => new Treatment
        {
            Id = t.Id,
            UserId = userId,
            Insulin = t.Insulin,
            Carbs = t.Carbs,
            Date = t.CreatedAt,
            Type = t.EventType
        });

        //await repo.DeleteAllAsync(userId); // Clear existing for simplicity
        await repo.AddRangeAsync(entities);
        logger.LogInformation("Synced {Count} treatments.", treatments.Count);
    }

    private async Task SyncProfileAsync(INightscoutApi api, IUserProfileRepository repo, string userId)
    {
        logger.LogInformation("Syncing Profile...");
        var profiles = await api.GetProfileAsync();
        var profileDto = profiles.FirstOrDefault();

        if (profileDto != null && profileDto.Store.TryGetValue(profileDto.DefaultProfile, out var store))
        {
            var userProfile = new UserProfile
            {
                UserId = userId,
                TimeZone = store.TimeZone,
                BasalRates = store.Basal.Select(b => new TimeValue
                {
                    Time = b.Time,
                    Value = b.Value,
                    TimeAsSeconds = b.TimeAsSeconds
                }).ToList(),
                Sensitivity = store.Sensitivity.Select(s => new TimeValue
                {
                    Time = s.Time,
                    Value = s.Value,
                    TimeAsSeconds = s.TimeAsSeconds
                }).ToList(),
                CarbRatio = store.CarbRatio.Select(c => new TimeValue
                {
                    Time = c.Time,
                    Value = c.Value,
                    TimeAsSeconds = c.TimeAsSeconds
                }).ToList()
            };

            //await repo.DeleteAllAsync(userId); // Clear existing profile
            await repo.SaveAsync(userProfile);
            logger.LogInformation("Synced User Profile.");
        }
    }
}
