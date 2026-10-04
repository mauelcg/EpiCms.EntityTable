using System.Data;

namespace Omnicell.EntityTable.Abstractions;

public enum EntityTableDataScope
{
    Global,
    PerUser,
    PerAdmin
}

public enum EntityTableColumnDataType
{
    String,
    Number,
    Date,
    DateTime,
    Boolean,
    Enum
}

public enum EntityTableSortDirection
{
    Asc,
    Desc
}

public sealed class EntityTableColumn
{
    public required string Name { get; init; }
    public string? Label { get; init; }
    public EntityTableColumnDataType DataType { get; init; }
    public bool Sortable { get; init; } = true;
    public bool Filterable { get; init; }
    public bool Showable { get; init; } = true;
    public int? Order { get; init; }
    public string? Format { get; init; }
}

public sealed record EntityTableDefinition
{
    public required string SourceKey { get; init; }
    public string? Title { get; init; }
    public required string TableName { get; init; }
    public required string DefaultSortColumn { get; init; }
    public string? DateColumnName { get; init; }
    public string? StatusColumnName { get; init; }
    public EntityTableDataScope Scope { get; init; }
    public required IReadOnlyList<EntityTableColumn> Columns { get; init; }
    public EntityTableSortDirection DefaultSortDirection { get; init; } = EntityTableSortDirection.Desc;
    public IReadOnlyList<string>? SearchableColumnNames { get; init; }
    public IReadOnlyList<string> AllowedColumnNames => Columns.Select(column => column.Name).ToArray();
}

public sealed class EntityTableQuery
{
    public string? Search { get; init; }
    public string? SortColumn { get; init; }
    public string SortDirection { get; init; } = "asc";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public int? Month { get; init; }
    public int? Year { get; init; }
    public string? Status { get; init; }
}

public sealed class EntityTableSchema
{
    public string? SourceKey { get; init; }
    public string? Title { get; init; }
    public string? StatusColumnName { get; init; }
    public required IReadOnlyList<EntityTableColumn> Columns { get; init; }
    public string? DefaultSortColumn { get; init; }
    public EntityTableSortDirection DefaultSortDirection { get; init; }
}

public sealed class EntityTableFilters
{
    public IReadOnlyList<int> Years { get; init; } = [];
    public IReadOnlyList<int> Months { get; init; } = [];
}

public sealed class EntityTablePage<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public int TotalCount { get; init; }
}

public interface IEntityTableConnectionFactory
{
    IDbConnection Create();
}

public interface IEntityTableRegistry
{
    EntityTableDefinition Get(string sourceKey);
}

public interface IEntityTableService
{
    Task<EntityTableSchema> GetSchemaAsync(string sourceKey);
    Task<EntityTablePage<Dictionary<string, object>>> GetRowsAsync(string sourceKey, EntityTableQuery query, int? currentUserId);
    Task<EntityTableFilters> GetFiltersAsync(string sourceKey, int? currentUserId);
}

public sealed class UnknownEntityTableException(string sourceKey)
    : Exception($"No data source registered for key '{sourceKey}'.");
