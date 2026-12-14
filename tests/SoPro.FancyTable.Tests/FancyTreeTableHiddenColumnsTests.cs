using Bunit;
using Microsoft.AspNetCore.Components;
using SoPro.FancyTable.Components;
using Xunit;

public sealed class FancyTreeTableHiddenColumnsTests : BunitContext
{
    private sealed class Node(string name, string kind, params Node[] children)
    {
        public string Name { get; } = name;
        public string Kind { get; } = kind;
        public IReadOnlyList<Node> Children { get; } = children;
    }

    private static readonly List<Node> Roots = [new Node("Root", "Folder", new Node("Child", "File"))];

    // Stored layouts are complete, as ColumnLayoutChanged reports every column; a partial one would also reorder.
    private static readonly List<FancyColumnLayout> StoredWithNameHidden =
    [
        new FancyColumnLayout("name") { Hidden = true },
        new FancyColumnLayout("kind")
    ];

    private static readonly List<FancyColumnLayout> StoredWithKindHidden =
    [
        new FancyColumnLayout("name"),
        new FancyColumnLayout("kind") { Hidden = true }
    ];

    private IReadOnlyList<FancyColumnLayout>? reported;

    public FancyTreeTableHiddenColumnsTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static List<FancyColumn<Node>> Columns()
    {
        return
        [
            new FancyColumn<Node> { Key = "name", Title = "Name", ValueSelector = n => n.Name, Hideable = true },
            new FancyColumn<Node> { Key = "kind", Title = "Kind", ValueSelector = n => n.Kind, Hideable = true }
        ];
    }

    private IRenderedComponent<FancyTreeTable<Node>> RenderTreeTable(
        IReadOnlyList<FancyColumnLayout>? initial = null,
        bool enableReordering = false)
    {
        return Render<FancyTreeTable<Node>>(parameters => parameters
            .Add(p => p.Items, Roots)
            .Add(p => p.Columns, Columns())
            .Add(p => p.ChildItemsSelector, n => n.Children)
            .Add(p => p.EnableColumnReordering, enableReordering)
            .Add(p => p.InitialColumnLayout, initial)
            .Add(p => p.ColumnLayoutChanged, EventCallback.Factory.Create<IReadOnlyList<FancyColumnLayout>>(this, layout => reported = layout)));
    }

    [Fact]
    public void InitialColumnLayout_HidesStoredColumns()
    {
        IRenderedComponent<FancyTreeTable<Node>> cut = RenderTreeTable(StoredWithKindHidden);

        Assert.Empty(cut.FindAll("th[data-column-key='kind']"));
    }

    [Fact]
    public void RestoreButton_RaisesLayoutWithoutHiddenFlag()
    {
        IRenderedComponent<FancyTreeTable<Node>> cut = RenderTreeTable(StoredWithKindHidden);

        cut.FindAll("button:has(i.bi-eye)").Single(button => button.TextContent.Trim() == "Kind").Click();

        Assert.Single(cut.FindAll("th[data-column-key='kind']"));
        Assert.Equal([new FancyColumnLayout("name"), new FancyColumnLayout("kind")], reported);
    }

    [Fact]
    public void HideButton_RaisesLayoutWithHiddenFlag()
    {
        IRenderedComponent<FancyTreeTable<Node>> cut = RenderTreeTable();

        cut.Find("th[data-column-key='kind'] button:has(i.bi-eye-slash)").Click();

        Assert.Equal([new FancyColumnLayout("name"), new FancyColumnLayout("kind") { Hidden = true }], reported);
    }

    [Fact]
    public void PinnedFirstColumn_StaysVisibleDespiteStoredHiddenFlag()
    {
        IRenderedComponent<FancyTreeTable<Node>> cut = RenderTreeTable(StoredWithNameHidden, enableReordering: true);

        Assert.Single(cut.FindAll("th[data-column-key='name']"));
        Assert.Empty(cut.FindAll("button:has(i.bi-eye)"));
    }

    [Fact]
    public void FirstColumn_CanBeHiddenWithoutReordering()
    {
        IRenderedComponent<FancyTreeTable<Node>> cut = RenderTreeTable(StoredWithNameHidden, enableReordering: false);

        Assert.Empty(cut.FindAll("th[data-column-key='name']"));
    }
}
