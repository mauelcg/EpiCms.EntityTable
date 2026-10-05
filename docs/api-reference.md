# EntityTable API and implementation reference

This guide was compared with the current abstractions, registry, Dapper
implementation, tests, and consumer sample.

## Purpose and boundaries

EntityTable describes host-owned relational tables as safe, explicit metadata
and provides schema, row, and filter read operations. The abstraction project
does not choose a database connection lifecycle. The Dapper SQL Server adapter
uses a host-provided `IEntityTableConnectionFactory`, parameterizes user input,
and interpolates only identifiers accepted by the registry.

The host remains responsible for HTTP routes, authentication/authorization,
current-user identity, actual connection configuration, and whether exposed
table/column metadata is appropriate for a particular user.

## Abstractions

### Enumerations

- `EntityTableDataScope`: `Global`, `PerUser`, `PerAdmin` configuration values.
  The current Dapper adapter enforces `PerUser`; it does not add a special
  predicate for `PerAdmin`, so that value currently behaves like Global.
- `EntityTableColumnDataType`: consumer-facing `String`, `Number`, `Date`,
  `DateTime`, `Boolean`, and `Enum` presentation types. The query service does
  not coerce row values based on this enum.
- `EntityTableSortDirection`: default-sort metadata (`Asc` / `Desc`).

### `EntityTableColumn`

Describes a selectable column:

- `Name`: database identifier, validated by `EntityTableRegistryBuilder`.
- `Label`: optional client-facing label.
- `DataType`: UI/type metadata; does not perform SQL conversion.
- `Sortable`: UI metadata. Query sorting is instead checked against the
  definition's allowed column names; this flag is not consulted by the adapter.
- `Filterable`, `Showable`, `Order`, `Format`: presentation/configuration
  metadata; the adapter passes selected columns as configured and does not
  apply these flags itself.

### `EntityTableDefinition`

Declares one named data source: `SourceKey`, optional `Title`, validated
`TableName`, required `DefaultSortColumn`, optional date/status column names,
scope, `Columns`, default sort direction, and optional searchable-column list.
`AllowedColumnNames` projects the column names to a new array and is used for
SELECT projection and sort allow-list validation.

Validation requires a source key, safe table/column identifiers, at least one
column, a default sort column present in the columns, configured date/status
columns to be declared, and search columns to belong to `Columns`.

### Query/result DTOs

- `EntityTableQuery`: `Search`, optional `SortColumn`, string
  `SortDirection`, one-based `Page`/`PageSize`, optional `Month`/`Year`, and
  optional `Status`.
- `EntityTableSchema`: source/title/status column, columns, and default sort
  metadata returned to clients.
- `EntityTableFilters`: currently exposes `Years` and `Months`, both default
  empty; the SQL Server adapter fills Years only.
- `EntityTablePage<T>`: read-only item list and `TotalCount`.

### Interfaces and exception

- `IEntityTableConnectionFactory.Create()`: host returns an openable
  `IDbConnection`; the adapter disposes it with `using`.
- `IEntityTableRegistry.Get(sourceKey)`: resolves a source or throws
  `UnknownEntityTableException`.
- `IEntityTableService.GetSchemaAsync(...)`: reads public schema.
- `IEntityTableService.GetRowsAsync(..., currentUserId)`: executes filtered,
  ordered, paged rows and count.
- `IEntityTableService.GetFiltersAsync(..., currentUserId)`: returns available
  date filter values.
- `UnknownEntityTableException`: identifies an unregistered source key in its
  message.

## Registry implementation

### `EntityTableRegistryBuilder`

- `Register(EntityTableDefinition)`: rejects null, validates configuration,
  and stores each source once using an ordinal case-insensitive dictionary.
  Duplicate keys throw `InvalidOperationException`; invalid declarations throw
  `ArgumentException`. Returns the builder for chaining.
- `Build()`: creates an `IEntityTableRegistry` from the registered source
  definitions.
- `Validate(...)`: checks required source/table/columns/default sort and the
  date/status/search column relationships.
- `ValidateConfiguredColumn(...)`: verifies a configured date/status column
  occurs in the declared columns.
- `IsIdentifier(...)`: uses `^[A-Za-z_][A-Za-z0-9_]*$` for table and column
  identifiers.

### `EntityTableRegistry.Get`

Looks up a source key case-insensitively and throws
`UnknownEntityTableException` when absent. It returns the registered definition
instance; the registry is intended to be built once during DI setup.

## SQL Server adapter

### `DapperEntityTableService.GetSchemaAsync`

Gets the definition by source key and returns the corresponding
`EntityTableSchema`. Does not open a DB connection.

### `DapperEntityTableService.GetRowsAsync`

1. Rejects a null query and validates paging/date ranges.
2. Resolves requested sort column against the declared allowed columns or uses
   `DefaultSortColumn`; invalid requested columns throw.
3. Converts direction to `DESC` only when the value equals `desc` ignoring case;
   otherwise uses `ASC`.
4. Creates a connection and composes WHERE predicates:
   - `AddUserScope` adds `UserId = @UserId` only for `PerUser`.
   - `AddSearch` searches configured searchable columns, or all allowed columns
     when no search list is supplied; the search value is a parameter.
   - `AddDateFilters` applies `YEAR(...)` / `MONTH(...)` only when a date column
     is configured.
   - `AddStatusFilter` accepts `read`/`unread` only if a status column exists,
     mapping them to boolean true/false; other values throw.
5. Executes a projected, ordered SQL Server OFFSET/FETCH query plus a separate
   count query using the same predicates.
6. Converts Dapper rows to dictionaries whose keys use camel case and returns
   them with the total count.

The validated identifiers are inserted into SQL; user-provided values are
parameters. Review registry validation carefully if adding any new interpolated
identifier. The current adapter does not enforce `EntityTableColumn.Sortable`,
`Filterable`, or scope `PerAdmin`. It also does not apply
`EntityTableDefinition.DefaultSortDirection` to row queries: absent a query
direction override, `EntityTableQuery.SortDirection` defaults to ascending.

### `DapperEntityTableService.GetFiltersAsync`

Resolves the definition. If `DateColumnName` is absent, returns empty filters
without opening a connection. Otherwise queries distinct `YEAR(dateColumn)`
values, applying `AddUserScope`; returns years in ascending order. It does not
populate `Months`.

### Private query helpers

- `ResolveSortColumn(...)`: default fallback and case-insensitive allow-list
  check.
- `ValidatePaging(...)`: requires page and page size >= 1; checks multiplication
  overflow and constrains year to 1900–9999 and month to 1–12.
- `AddUserScope(...)`: currently limits only `PerUser` definitions.
- `AddSearch(...)`: ORs `LIKE @Search` over configured/searchable columns.
- `AddDateFilters(...)`: adds optional year/month predicates when configured.
- `AddStatusFilter(...)`: maps `"read"` to true and `"unread"` to false.
- `ToDictionary(...)`: camel-cases keys and preserves values; unexpected
  non-dictionary rows become an empty dictionary.

### `EntityTableServiceCollectionExtensions`

- `AddDapperEntityTables(IServiceCollection)`: `TryAddScoped` registration for
  `IEntityTableService`; hosts may register an alternative first.
- `AddEntityTableSources(IServiceCollection, configure)`: validates arguments,
  creates a builder, invokes the host configuration delegate, then registers
  the built registry singleton. Register a host
  `IEntityTableConnectionFactory` separately.

## Tests, gaps, and context-management suggestions

Current tests cover identifier rejection (SQL-injection-shaped date column),
required configured status columns, case-insensitive lookup, and duplicate
source rejection. The consumer sample verifies DI registration, source
registration, schema lookup, and that schema lookup does not open a DB
connection. There are no adapter/database integration tests for SQL text,
filters, paging, result shaping, or `PerUser` scoping.

For compact AI context, start with this API guide and `architecture.mmd`; read
the named source method only when modifying its behavior. Keep the guide
consistent with tests, and record current limitations explicitly so future
agents do not assume a config flag is enforced when the implementation does
not use it.
