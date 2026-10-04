using Omnicell.EntityTable.Abstractions;
using Xunit;

namespace Omnicell.EntityTable.Tests;

public sealed class EntityTableRegistryTests
{
    [Fact]
    public void Register_RejectsUnsafeDateColumnIdentifiers()
    {
        var builder = new EntityTableRegistryBuilder();
        var definition = ValidDefinition() with
        {
            DateColumnName = "CreatedDate); DROP TABLE UserAlerts;--"
        };

        Assert.Throws<ArgumentException>(() => builder.Register(definition));
    }

    [Fact]
    public void Register_RequiresConfiguredStatusColumnToBeDeclared()
    {
        var builder = new EntityTableRegistryBuilder();
        var definition = ValidDefinition() with { StatusColumnName = "MissingStatus" };

        Assert.Throws<ArgumentException>(() => builder.Register(definition));
    }

    [Fact]
    public void Registry_LooksUpSourcesCaseInsensitively()
    {
        var definition = ValidDefinition();
        var registry = new EntityTableRegistryBuilder()
            .Register(definition)
            .Build();

        Assert.Same(definition, registry.Get("ALERTS"));
    }

    [Fact]
    public void Register_RejectsDuplicateSourceKeysIgnoringCase()
    {
        var builder = new EntityTableRegistryBuilder();

        builder.Register(ValidDefinition());

        Assert.Throws<InvalidOperationException>(() =>
            builder.Register(ValidDefinition() with { SourceKey = "ALERTS" }));
    }

    private static EntityTableDefinition ValidDefinition() => new()
    {
        SourceKey = "alerts",
        TableName = "UserAlerts",
        DefaultSortColumn = "CreatedDate",
        DateColumnName = "CreatedDate",
        Columns =
        [
            new() { Name = "CreatedDate", DataType = EntityTableColumnDataType.Date },
            new() { Name = "IsRead", DataType = EntityTableColumnDataType.Boolean }
        ]
    };
}
