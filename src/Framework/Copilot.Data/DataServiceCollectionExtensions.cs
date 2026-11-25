using Microsoft.Extensions.DependencyInjection;

namespace Copilot.Data;

/// <summary>Registers the data sources and per-request sessions (20/02 §5.1).</summary>
public static class DataServiceCollectionExtensions
{
    public static IServiceCollection AddCopilotData(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton(DataSources.Create(connectionString));
        services.AddScoped<ReadSession>();
        services.AddScoped<WriteSession>();
        services.AddScoped<IReadSession>(sp => sp.GetRequiredService<ReadSession>());
        services.AddScoped<IWriteSession>(sp => sp.GetRequiredService<WriteSession>());
        return services;
    }
}
