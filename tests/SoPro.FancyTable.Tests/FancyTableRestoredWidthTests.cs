using Bunit;
using SoPro.FancyTable.Components;
using Xunit;

public sealed class FancyTableRestoredWidthTests : BunitContext
{
    private sealed record Item(string Name, string Kind);

    private static readonly List<Item> Items = [new Item("Root", "Folder")];

    private static readonly List<FancyColumnLayout> StoredWidths = [new FancyColumnLayout("name", 120), new FancyColumnLayout("kind", 80.25)];

    private const string FixedTableStyle = "table-layout:fixed;width:200.25px;";

    public FancyTableRestoredWidthTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static List<FancyColumn<Item>> Columns() =>
    [
        new FancyColumn<Item> { Key = "name", Title = "Name", ValueSelector = item => item.Name },
        new FancyColumn<Item> { Key = "kind", Title = "Kind", ValueSelector = item => item.Kind }
    ];

    [Fact]
    public void FancyTable_WithStoredWidths_FixesTableWidthLikeAResize()
    {
        IRenderedComponent<FancyTable<Item>> cut = Render<FancyTable<Item>>(parameters => parameters
            .Add(p => p.Items, Items)
            .Add(p => p.Columns, Columns())
            .Add(p => p.InitialColumnLayout, StoredWidths));

        Assert.Equal(FixedTableStyle, cut.Find("table").GetAttribute("style"));
    }

    [Fact]
    public void FancyTreeTable_WithStoredWidths_FixesTableWidthLikeAResize()
    {
        IRenderedComponent<FancyTreeTable<Item>> cut = Render<FancyTreeTable<Item>>(parameters => parameters
            .Add(p => p.Items, Items)
            .Add(p => p.Columns, Columns())
            .Add(p => p.ChildItemsSelector, _ => [])
            .Add(p => p.InitialColumnLayout, StoredWidths));

        Assert.Equal(FixedTableStyle, cut.Find("table").GetAttribute("style"));
    }

    [Fact]
    public void FancyTable_WithoutStoredWidths_LeavesTableUnstyled()
    {
        IRenderedComponent<FancyTable<Item>> cut = Render<FancyTable<Item>>(parameters => parameters
            .Add(p => p.Items, Items)
            .Add(p => p.Columns, Columns()));

        Assert.False(cut.Find("table").HasAttribute("style"));
    }
}
