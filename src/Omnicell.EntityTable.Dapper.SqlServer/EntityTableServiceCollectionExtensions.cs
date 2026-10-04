using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Omnicell.EntityTable.Abstractions;

namespace Omnicell.EntityTable.Dapper.SqlServer;

public static class EntityTableServiceCollectionExtensions
{
    public static IServiceCollection AddDapperEntityTables(this IServiceCollection services)
    {
        services.TryAddScoped<IEntityTableService, DapperEntityTableService>();
        return services;
    }

    public static IServiceCollection AddEntityTableSources(
        this IServiceCollection services,
        Action<EntityTableRegistryBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new EntityTableRegistryBuilder();
        configure(builder);
        services.AddSingleton(builder.Build());
        return services;
    }
}
