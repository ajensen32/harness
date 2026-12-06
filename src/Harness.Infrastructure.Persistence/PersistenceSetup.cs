using Harness.Application.Delivery;
using Harness.Infrastructure.Persistence.Delivery;
using Harness.Application.Projects;
using Harness.Infrastructure.Persistence.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harness.Infrastructure.Persistence;

public static class PersistenceSetup
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connection)
    {
        services.AddDbContext<HarnessDbContext>(o => o.UseNpgsql(connection));
        services.AddScoped<IOverviewStore, OverviewStore>();
        services.AddScoped<IDeliveryStore, DeliveryStore>();
        return services.AddScoped<IProjectStore, ProjectStore>();
    }

    public static async Task MigrateAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<HarnessDbContext>().Database.MigrateAsync();
    }
}
