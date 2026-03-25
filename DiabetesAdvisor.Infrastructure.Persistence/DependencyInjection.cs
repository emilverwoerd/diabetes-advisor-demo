using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DiabetesAdvisor.Infrastructure.Persistence;

public static class DependencyInjection
{
    private const string DatabaseName = "DiabetesAdvisorDB";

    public static void AddAspirePersistence(this IHostApplicationBuilder builder)
    {
        builder.AddAzureCosmosClient("cosmos", configureClientOptions: options =>
        {
            options.Serializer = new CosmosSystemTextJsonSerializer();
        });
    }

    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddSingleton(DatabaseName);

        services.AddScoped<IGlucoseRepository, CosmosGlucoseRepository>();
        services.AddScoped<ITreatmentRepository, CosmosTreatmentRepository>();
        services.AddScoped<IUserProfileRepository, CosmosUserProfileRepository>();

        return services;
    }

    public static async Task InitializeDatabaseAsync(this IHost host)
    {
        using var scope = host.Services.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<CosmosClient>();

        //var db = client.GetDatabase(databaseName);
        //if (db != null)
        //{
        //    try
        //    {
        //        await db.DeleteAsync();
        //    }
        //    catch (Exception) { }
        //}

        var database = await client.CreateDatabaseIfNotExistsAsync(DatabaseName);
        await database.Database.CreateContainerIfNotExistsAsync("entries", "/userId");
        await database.Database.CreateContainerIfNotExistsAsync("treatments", "/userId");
        await database.Database.CreateContainerIfNotExistsAsync("profiles", "/userId");
    }
}