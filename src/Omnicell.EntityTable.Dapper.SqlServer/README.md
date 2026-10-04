# Omnicell.EntityTable.Dapper.SqlServer

Dapper-based SQL Server query implementation for `IEntityTableService`.
Targets .NET 8 and relies on a host-provided `IEntityTableConnectionFactory`.

Register the query service and sources after registering the host's connection
factory:

```csharp
services.AddDapperEntityTables();
services.AddScoped<IEntityTableConnectionFactory, MyConnectionFactory>();
services.AddEntityTableSources(sources =>
{
    sources.Register(new EntityTableDefinition
    {
        SourceKey = "alerts",
        TableName = "UserAlerts",
        DefaultSortColumn = "CreatedDate",
        Scope = EntityTableDataScope.PerUser,
        DateColumnName = "CreatedDate",
        StatusColumnName = "IsRead",
        Columns =
        [
            new() { Name = "Id", DataType = EntityTableColumnDataType.Number },
            new() { Name = "CreatedDate", DataType = EntityTableColumnDataType.Date },
            new() { Name = "IsRead", DataType = EntityTableColumnDataType.Boolean }
        ]
    });
});
```

Only configured identifiers are interpolated into SQL. Search, status, date,
offset, and page-size values are passed as parameters. Host applications own
HTTP endpoints, authentication, connection lifecycle, and concrete source
definitions.
