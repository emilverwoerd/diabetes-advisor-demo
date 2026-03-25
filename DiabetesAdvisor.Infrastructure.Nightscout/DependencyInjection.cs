using Microsoft.Extensions.DependencyInjection;

namespace DiabetesAdvisor.Infrastructure.Nightscout;

public static class DependencyInjection
{
    public static IServiceCollection AddNightscoutClient(this IServiceCollection services, string baseUrl, string token)
    {
        // the real implementation would use Refit to create the client for now dummy data
        //services.AddRefitClient<INightscoutApi>()
        //    .ConfigureHttpClient(c =>
        //    {
        //        c.BaseAddress = new Uri(baseUrl);
        //        if (!string.IsNullOrEmpty(token))
        //        {
        //            // Nightscout often uses API_SECRET as a query param or header, 
        //            // but standard auth header is also supported by some versions or proxies.
        //            // For simplicity, we'll assume it might be needed as a header or handled by the caller.
        //            // If it's a query param, we might need an interceptor.
        //            // For now, let's just set it as a default header if provided.
        //            c.DefaultRequestHeaders.Add("api-secret", token);
        //        }
        //    });

        services.AddSingleton<INightscoutApi, FakeNightscoutApi>();

        return services;
    }
}
