using Microsoft.Extensions.DependencyInjection;
using Omnicell.EntityTable.Abstractions;
using Omnicell.EntityTable.Dapper.SqlServer;

var services = new ServiceCollection();
services.AddDapperEntityTables();
services.AddEntityTableSources(sources =>
{
    sources.Register(new EntityTableDefinition
    {
        SourceKey = "consumer-sample",
        Title = "Consumer sample",
        TableName = "ConsumerRows",
        DefaultSortColumn = "Id",
        Scope = EntityTableDataScope.Global,
        Columns = [new() { Name = "Id", DataType = EntityTableColumnDataType.Number }]
    });
});
services.AddSingleton<IEntityTableConnectionFactory, UnusedConnectionFactory>();

using var provider = services.BuildServiceProvider();
using var scope = provider.CreateScope();
var schema = await scope.ServiceProvider.GetRequiredService<IEntityTableService>().GetSchemaAsync("consumer-sample");

if (schema.SourceKey != "consumer-sample" ||
    schema.Columns.Single().Name != "Id" ||
    scope.ServiceProvider.GetRequiredService<IEntityTableRegistry>().Get("CONSUMER-SAMPLE").TableName != "ConsumerRows")
{
    throw new InvalidOperationException("Entity-table package composition failed.");
}

Console.WriteLine("EntityTable package consumer check passed.");

public sealed class UnusedConnectionFactory : IEntityTableConnectionFactory
{
    public System.Data.IDbConnection Create() =>
        throw new InvalidOperationException("The schema check should not open a database connection.");
}
