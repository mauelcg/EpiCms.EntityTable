using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Omnicell.EntityTable.Abstractions;

namespace Omnicell.EntityTable.Dapper.SqlServer;

public sealed class DapperEntityTableService(
    IEntityTableRegistry registry,
    IEntityTableConnectionFactory connectionFactory) : IEntityTableService
{
    private static readonly JsonNamingPolicy CamelCase = JsonNamingPolicy.CamelCase;

    public async Task<EntityTablePage<Dictionary<string, object>>> GetRowsAsync(
        string sourceKey,
        EntityTableQuery query,
        int? currentUserId)
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidatePaging(query);

        var definition = registry.Get(sourceKey);
        var sortColumn = ResolveSortColumn(definition, query.SortColumn);
        var sortDirection = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase)
            ? "DESC"
            : "ASC";

        using var connection = connectionFactory.Create();
        var whereClauses = new List<string>();
        var parameters = new DynamicParameters();

        AddUserScope(definition, currentUserId, whereClauses, parameters);
        AddSearch(definition, query.Search, whereClauses, parameters);
        AddDateFilters(definition, query, whereClauses, parameters);
        AddStatusFilter(definition, query.Status, whereClauses, parameters);

        var whereSql = whereClauses.Count == 0 ? string.Empty : $"WHERE {string.Join(" AND ", whereClauses)}";
        var columns = string.Join(", ", definition.AllowedColumnNames);
        var offset = checked((query.Page - 1) * query.PageSize);
        parameters.Add("Offset", offset);
        parameters.Add("PageSize", query.PageSize);

        var sql = $"""
            SELECT {columns} FROM {definition.TableName}
            {whereSql}
            ORDER BY {sortColumn} {sortDirection}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            """;
        var rows = (await connection.QueryAsync(sql, parameters)).ToList();
        var countSql = $"SELECT COUNT(*) FROM {definition.TableName} {whereSql}";
        var total = await connection.ExecuteScalarAsync<int>(countSql, parameters);

        return new EntityTablePage<Dictionary<string, object>>
        {
            Items = rows.Select(ToDictionary).ToArray(),
            TotalCount = total
        };
    }

    public async Task<EntityTableFilters> GetFiltersAsync(string sourceKey, int? currentUserId)
    {
        var definition = registry.Get(sourceKey);
        var years = Array.Empty<int>();

        if (!string.IsNullOrWhiteSpace(definition.DateColumnName))
        {
            using var connection = connectionFactory.Create();
            var clauses = new List<string>();
            var parameters = new DynamicParameters();
            AddUserScope(definition, currentUserId, clauses, parameters);
            var whereSql = clauses.Count == 0 ? string.Empty : $"WHERE {string.Join(" AND ", clauses)}";
            var sql = $"""
                SELECT DISTINCT YEAR({definition.DateColumnName})
                FROM {definition.TableName}
                {whereSql}
                ORDER BY YEAR({definition.DateColumnName})
                """;
            years = (await connection.QueryAsync<int>(sql, parameters)).ToArray();
        }

        return new EntityTableFilters { Years = years };
    }

    public Task<EntityTableSchema> GetSchemaAsync(string sourceKey)
    {
        var definition = registry.Get(sourceKey);
        return Task.FromResult(new EntityTableSchema
        {
            SourceKey = definition.SourceKey,
            Title = definition.Title,
            Columns = definition.Columns,
            DefaultSortColumn = definition.DefaultSortColumn,
            DefaultSortDirection = definition.DefaultSortDirection,
            StatusColumnName = definition.StatusColumnName
        });
    }

    private static string ResolveSortColumn(EntityTableDefinition definition, string? requestedSortColumn)
    {
        if (string.IsNullOrWhiteSpace(requestedSortColumn))
            return definition.DefaultSortColumn;

        return definition.AllowedColumnNames.FirstOrDefault(column =>
                   string.Equals(column, requestedSortColumn, StringComparison.OrdinalIgnoreCase))
               ?? throw new ArgumentException($"Invalid sort column '{requestedSortColumn}'.", nameof(EntityTableQuery.SortColumn));
    }

    private static void ValidatePaging(EntityTableQuery query)
    {
        if (query.Page < 1)
            throw new ArgumentOutOfRangeException(nameof(query.Page), "Page must be 1 or greater.");
        if (query.PageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(query.PageSize), "PageSize must be 1 or greater.");
        _ = checked((query.Page - 1) * query.PageSize);
        if (query.Year is < 1900 or > 9999)
            throw new ArgumentOutOfRangeException(nameof(query.Year), "Year is out of range.");
        if (query.Month is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(query.Month), "Month must be between 1 and 12.");
    }

    private static void AddUserScope(
        EntityTableDefinition definition,
        int? currentUserId,
        ICollection<string> clauses,
        DynamicParameters parameters)
    {
        if (definition.Scope == EntityTableDataScope.PerUser)
        {
            clauses.Add("UserId = @UserId");
            parameters.Add("UserId", currentUserId);
        }
    }

    private static void AddSearch(
        EntityTableDefinition definition,
        string? search,
        ICollection<string> clauses,
        DynamicParameters parameters)
    {
        if (string.IsNullOrWhiteSpace(search))
            return;

        var searchableColumns = definition.SearchableColumnNames ?? definition.AllowedColumnNames;
        if (searchableColumns.Count == 0)
            return;

        clauses.Add($"({string.Join(" OR ", searchableColumns.Select(column => $"{column} LIKE @Search"))})");
        parameters.Add("Search", $"%{search}%");
    }

    private static void AddDateFilters(
        EntityTableDefinition definition,
        EntityTableQuery query,
        ICollection<string> clauses,
        DynamicParameters parameters)
    {
        if (string.IsNullOrWhiteSpace(definition.DateColumnName))
            return;

        if (query.Year.HasValue)
        {
            clauses.Add($"YEAR({definition.DateColumnName}) = @Year");
            parameters.Add("Year", query.Year.Value);
        }

        if (query.Month.HasValue)
        {
            clauses.Add($"MONTH({definition.DateColumnName}) = @Month");
            parameters.Add("Month", query.Month.Value);
        }
    }

    private static void AddStatusFilter(
        EntityTableDefinition definition,
        string? status,
        ICollection<string> clauses,
        DynamicParameters parameters)
    {
        if (string.IsNullOrWhiteSpace(definition.StatusColumnName) || string.IsNullOrWhiteSpace(status))
            return;

        var isRead = status.Equals("read", StringComparison.OrdinalIgnoreCase)
            ? true
            : status.Equals("unread", StringComparison.OrdinalIgnoreCase)
                ? false
                : throw new ArgumentException($"Invalid status '{status}'. Expected 'read' or 'unread'.", nameof(EntityTableQuery.Status));

        clauses.Add($"{definition.StatusColumnName} = @IsRead");
        parameters.Add("IsRead", isRead);
    }

    private static Dictionary<string, object> ToDictionary(dynamic row)
    {
        if (row is not IDictionary<string, object> values)
            return new Dictionary<string, object>();

        return values.ToDictionary(
            pair => CamelCase.ConvertName(pair.Key),
            pair => pair.Value,
            StringComparer.OrdinalIgnoreCase);
    }
}
