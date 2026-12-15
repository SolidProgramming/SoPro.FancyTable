using System.Text.Json;

public sealed class FancyColumnLayoutControllerTests
{
    private sealed record Person(string Name);

    private static FancyColumn<Person> Column(string key, bool hideable = true)
    {
        return new FancyColumn<Person>
        {
            Key = key,
            Title = key,
            ValueSelector = p => p.Name,
            Hideable = hideable
        };
    }

    private static List<FancyColumn<Person>> Columns(bool cityHideable = true)
    {
        return [Column("name", false), Column("city", cityHideable), Column("zip")];
    }

    private static FancyColumnLayoutController<Person> Synchronized(
        IReadOnlyList<FancyColumnLayout>? initialLayout = null,
        string? pinnedColumnKey = null)
    {
        FancyColumnLayoutController<Person> layout = new();
        layout.Synchronize(Columns(), initialLayout, pinnedColumnKey);
        return layout;
    }

    private static IEnumerable<string> Keys(IEnumerable<FancyColumn<Person>> columns) =>
        columns.Select(column => column.Key);

    [Fact]
    public void Synchronize_AppliesInitialHiddenOnceForHideableColumns()
    {
        FancyColumnLayoutController<Person> layout = Synchronized(
            [new FancyColumnLayout("name") { Hidden = true }, new FancyColumnLayout("city") { Hidden = true }]);

        layout.Synchronize(Columns(), [new FancyColumnLayout("zip") { Hidden = true }], pinnedColumnKey: null);

        Assert.Equal(["city"], Keys(layout.GetHiddenColumns()));
    }

    [Fact]
    public void Synchronize_ShowsPinnedColumn()
    {
        FancyColumnLayoutController<Person> layout = Synchronized(
            [new FancyColumnLayout("city") { Hidden = true }],
            pinnedColumnKey: "city");

        Assert.Empty(layout.GetHiddenColumns());
        Assert.False(layout.Hide("city"));
    }

    [Fact]
    public void Synchronize_ShowsColumnThatIsNoLongerHideable()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();
        layout.Hide("city");

        layout.Synchronize(Columns(cityHideable: false), null, pinnedColumnKey: null);

        Assert.Empty(layout.GetHiddenColumns());
    }

    [Fact]
    public void Synchronize_DropsHiddenStateOfRemovedColumn()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();
        layout.Hide("city");

        layout.Synchronize([Column("name", false), Column("zip")], null, pinnedColumnKey: null);
        layout.Synchronize(Columns(), null, pinnedColumnKey: null);

        Assert.Empty(layout.GetHiddenColumns());
    }

    [Fact]
    public void Synchronize_AppliesPinnedKeyOfEveryCall()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();
        layout.Hide("city");

        layout.Synchronize(Columns(), null, pinnedColumnKey: "city");
        Assert.Empty(layout.GetHiddenColumns());

        layout.Synchronize(Columns(), null, pinnedColumnKey: null);
        Assert.True(layout.Hide("city"));
    }

    [Fact]
    public void HideAndShow_ReturnWhetherStateChanged()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();

        Assert.True(layout.Hide("city"));
        Assert.False(layout.Hide("city"));
        Assert.False(layout.Hide("name"));
        Assert.False(layout.Hide("unknown"));
        Assert.True(layout.Show("city"));
        Assert.False(layout.Show("city"));
    }

    [Fact]
    public void GetLayout_CarriesHiddenFlag()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();

        layout.Hide("zip");

        Assert.Equal(
            [new FancyColumnLayout("name"), new FancyColumnLayout("city"), new FancyColumnLayout("zip") { Hidden = true }],
            layout.GetLayout());
    }

    [Fact]
    public void GetHiddenColumns_FollowsLayoutOrderNotHideOrder()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();
        layout.TryReorder("zip", "city", insertAfter: false, pinnedColumnKey: null);

        layout.Hide("city");
        layout.Hide("zip");

        Assert.Equal(["zip", "city"], Keys(layout.GetHiddenColumns()));
        Assert.Equal(["name"], Keys(layout.GetVisibleColumns()));
    }

    [Fact]
    public void GetVisibleColumns_FollowsLayoutOrder()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();

        layout.TryReorder("zip", "city", insertAfter: false, pinnedColumnKey: null);

        Assert.Equal(["name", "zip", "city"], Keys(layout.GetVisibleColumns()));
    }

    [Fact]
    public void ApplyMeasuredWidths_KeepsHiddenState()
    {
        FancyColumnLayoutController<Person> layout = Synchronized();
        layout.Hide("city");

        layout.ApplyMeasuredWidths([new FancyColumnLayout("city", 100)]);

        Assert.Equal(["city"], Keys(layout.GetHiddenColumns()));
    }

    [Fact]
    public void FancyColumnLayout_DeserializesLayoutWithoutHiddenAsVisible()
    {
        List<FancyColumnLayout>? stored = JsonSerializer.Deserialize<List<FancyColumnLayout>>("""[{"Key":"name","Width":120}]""");

        Assert.Equal([new FancyColumnLayout("name", 120)], stored);
    }

    [Fact]
    public void FancyColumnLayout_DeserializesHidden()
    {
        List<FancyColumnLayout>? stored = JsonSerializer.Deserialize<List<FancyColumnLayout>>("""[{"Key":"city","Hidden":true}]""");

        Assert.Equal([new FancyColumnLayout("city") { Hidden = true }], stored);
    }

    [Fact]
    public void FancyColumnLayout_KeepsConstructorAndDeconstructOf17()
    {
        Type type = typeof(FancyColumnLayout);

        Assert.NotNull(type.GetConstructor([typeof(string), typeof(double?)]));
        Assert.Equal(2, type.GetMethod("Deconstruct")!.GetParameters().Length);
    }

    [Fact]
    public void GetTableStyle_WithoutWidths_ReturnsNullSoTableFillsContainer()
    {
        Assert.Null(Synchronized().GetTableStyle());
    }

    [Fact]
    public void GetTableStyle_WithWidthsOfAllVisibleColumns_FixesLayoutToTheirSum()
    {
        FancyColumnLayoutController<Person> layout = Synchronized(
            [new FancyColumnLayout("name", 100), new FancyColumnLayout("city", 50.5), new FancyColumnLayout("zip", 80) { Hidden = true }]);

        Assert.Equal("table-layout:fixed;width:150.5px;", layout.GetTableStyle());
    }

    [Fact]
    public void GetTableStyle_WithAVisibleColumnWithoutWidth_ReturnsNull()
    {
        FancyColumnLayoutController<Person> layout = Synchronized(
            [new FancyColumnLayout("name", 100), new FancyColumnLayout("city"), new FancyColumnLayout("zip", 80)]);

        Assert.Null(layout.GetTableStyle());
    }
}
