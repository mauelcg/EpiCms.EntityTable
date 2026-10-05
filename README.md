# EpiCms EntityTable

Reusable .NET 8 packages for configurable database-backed tables. The current
query adapter uses Dapper and SQL Server syntax. The package repository keeps
database queries and registry contracts reusable, while each application owns
its ASP.NET endpoints, authentication, database connection lifecycle, and
concrete table definitions.

## Packages

| Package | Purpose |
| --- | --- |
| `EpiCms.EntityTable.Abstractions` | Source/column definitions, registry, query/schema/filter contracts, and connection-factory interface. |
| `EpiCms.EntityTable.Dapper.SqlServer` | Dapper SQL Server implementation and dependency-injection extensions. |

The application-specific controller, authentication/current-user lookup, and
EF Core connection factory are not included. Other database providers or SQL
dialects should be implemented as separate adapters.

## Development

Requirements: .NET 8 SDK.

```sh
dotnet restore EpiCms.EntityTable.sln
dotnet test EpiCms.EntityTable.sln
dotnet pack src/EpiCms.EntityTable.Abstractions/EpiCms.EntityTable.Abstractions.csproj -c Release -o artifacts/packages
dotnet pack src/EpiCms.EntityTable.Dapper.SqlServer/EpiCms.EntityTable.Dapper.SqlServer.csproj -c Release -o artifacts/packages
dotnet restore samples/Consumer/Consumer.csproj
dotnet run --project samples/Consumer/Consumer.csproj
```

The consumer sample restores the packed packages from the local feed and checks
DI registration, source registration, and schema discovery. It does not connect
to a live database; database integration tests should run in a consuming
application with its real schema.

## Consume

Reference both packages, then register the Dapper service, a host-owned
connection factory, and source definitions:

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
        DateColumnName = "CreatedDate",
        Scope = EntityTableDataScope.PerUser,
        Columns =
        [
            new() { Name = "Id", DataType = EntityTableColumnDataType.Number },
            new() { Name = "CreatedDate", DataType = EntityTableColumnDataType.Date }
        ]
    });
});
```

Table and column identifiers are validated at source registration. Query values
are parameterized. Per-user scoping is applied by the query service; HTTP
authorization remains the consuming application's responsibility.

## Compatibility and release

Package versions are centrally managed in `Directory.Build.props`. Public
contract changes should follow SemVer. Configure approved private NuGet feeds
and CI credentials outside source control; never commit credentials.

## Architecture and API reference

- [Architecture diagram](docs/architecture.mmd)
- [API and implementation reference](docs/api-reference.md)
