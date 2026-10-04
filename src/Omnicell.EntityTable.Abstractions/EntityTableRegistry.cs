using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;

namespace Omnicell.EntityTable.Abstractions;

public sealed class EntityTableRegistryBuilder
{
    private static readonly Regex IdentifierPattern = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
    private readonly Dictionary<string, EntityTableDefinition> sources = new(StringComparer.OrdinalIgnoreCase);

    public EntityTableRegistryBuilder Register(EntityTableDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Validate(definition);

        if (!sources.TryAdd(definition.SourceKey, definition))
        {
            throw new InvalidOperationException($"Data source '{definition.SourceKey}' is already registered.");
        }

        return this;
    }

    public IEntityTableRegistry Build() => new EntityTableRegistry(sources);

    private static void Validate(EntityTableDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definition.SourceKey))
            throw new ArgumentException("SourceKey is required.", nameof(definition));
        if (!IsIdentifier(definition.TableName))
            throw new ArgumentException($"'{definition.SourceKey}': table name '{definition.TableName}' is not a valid identifier.", nameof(definition));
        if (definition.Columns is null || definition.Columns.Count == 0)
            throw new ArgumentException($"'{definition.SourceKey}': at least one column must be defined.", nameof(definition));
        if (!definition.Columns.Any(column => string.Equals(column.Name, definition.DefaultSortColumn, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"'{definition.SourceKey}': default sort column '{definition.DefaultSortColumn}' is not in Columns.", nameof(definition));

        foreach (var column in definition.Columns)
        {
            if (column is null || !IsIdentifier(column.Name))
                throw new ArgumentException($"'{definition.SourceKey}': column name '{column?.Name}' is not a valid identifier.", nameof(definition));
        }

        ValidateConfiguredColumn(definition, definition.DateColumnName, nameof(definition.DateColumnName));
        ValidateConfiguredColumn(definition, definition.StatusColumnName, nameof(definition.StatusColumnName));

        if (definition.SearchableColumnNames is not null &&
            definition.SearchableColumnNames.Any(column =>
                !definition.Columns.Any(configured => string.Equals(configured.Name, column, StringComparison.OrdinalIgnoreCase))))
        {
            throw new ArgumentException($"'{definition.SourceKey}': searchable columns must be included in Columns.", nameof(definition));
        }
    }

    private static void ValidateConfiguredColumn(EntityTableDefinition definition, string? columnName, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(columnName))
            return;

        if (!definition.Columns.Any(column => string.Equals(column.Name, columnName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException($"'{definition.SourceKey}': {propertyName} '{columnName}' is not in Columns.", nameof(definition));
        }
    }

    private static bool IsIdentifier(string? identifier) =>
        !string.IsNullOrWhiteSpace(identifier) && IdentifierPattern.IsMatch(identifier);
}

internal sealed class EntityTableRegistry(IReadOnlyDictionary<string, EntityTableDefinition> sources) : IEntityTableRegistry
{
    public EntityTableDefinition Get(string sourceKey)
    {
        if (!sources.TryGetValue(sourceKey, out var definition))
            throw new UnknownEntityTableException(sourceKey);

        return definition;
    }
}
