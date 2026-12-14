using Bunit;
using Microsoft.AspNetCore.Components;
using SoPro.FancyTable.Components;
using Xunit;

public sealed class FancyTableHiddenColumnsTests : BunitContext
{
    private sealed record Person(string Name, string City, string Zip);

    private static readonly List<Person> People =
    [
        new Person("Anna", "Berlin", "10115"),
        new Person("Bob", "Hamburg", "20095"),
        new Person("Cleo", "Munich", "80331")
    ];

    // A stored layout is always complete, as ColumnLayoutChanged reports every column; a partial one would also reorder.
    private static readonly List<FancyColumnLayout> StoredWithCityHidden =
    [
        new FancyColumnLayout("name"),
        new FancyColumnLayout("city") { Hidden = true },
        new FancyColumnLayout("zip")
    ];

    private IReadOnlyList<FancyColumnLayout>? reported;

    public FancyTableHiddenColumnsTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static List<FancyColumn<Person>> Columns()
    {
        return
        [
            new FancyColumn<Person> { Key = "name", Title = "Name", ValueSelector = p => p.Name },
            new FancyColumn<Person> { Key = "city", Title = "City", ValueSelector = p => p.City, Hideable = true },
            new FancyColumn<Person> { Key = "zip", Title = "Zip", ValueSelector = p => p.Zip, Hideable = true }
        ];
    }

    private IRenderedComponent<FancyTable<Person>> RenderTable(IReadOnlyList<FancyColumnLayout>? initial = null)
    {
        return Render<FancyTable<Person>>(parameters => parameters
            .Add(p => p.Items, People)
            .Add(p => p.Columns, Columns())
            .Add(p => p.InitialColumnLayout, initial)
            .Add(p => p.ColumnLayoutChanged, EventCallback.Factory.Create<IReadOnlyList<FancyColumnLayout>>(this, layout => reported = layout)));
    }

    private static void ClickHide(IRenderedComponent<FancyTable<Person>> cut, string key) =>
        cut.Find($"th[data-column-key='{key}'] button:has(i.bi-eye-slash)").Click();

    private static List<string> RestoreTitles(IRenderedComponent<FancyTable<Person>> cut) =>
        cut.FindAll("button:has(i.bi-eye)").Select(button => button.TextContent.Trim()).ToList();

    [Fact]
    public void InitialColumnLayout_HidesStoredColumns()
    {
        IRenderedComponent<FancyTable<Person>> cut = RenderTable(StoredWithCityHidden);

        Assert.Empty(cut.FindAll("th[data-column-key='city']"));
        Assert.Equal(["City"], RestoreTitles(cut));
    }

    [Fact]
    public void HideButton_RaisesLayoutWithHiddenFlag()
    {
        IRenderedComponent<FancyTable<Person>> cut = RenderTable();

        ClickHide(cut, "city");

        Assert.Equal(
            [new FancyColumnLayout("name"), new FancyColumnLayout("city") { Hidden = true }, new FancyColumnLayout("zip")],
            reported);
    }

    [Fact]
    public void RestoreButton_RaisesLayoutWithoutHiddenFlag()
    {
        IRenderedComponent<FancyTable<Person>> cut = RenderTable(StoredWithCityHidden);

        cut.FindAll("button:has(i.bi-eye)").Single(button => button.TextContent.Trim() == "City").Click();

        Assert.Single(cut.FindAll("th[data-column-key='city']"));
        Assert.Equal(
            [new FancyColumnLayout("name"), new FancyColumnLayout("city"), new FancyColumnLayout("zip")],
            reported);
    }

    [Fact]
    public void RestoreButtons_FollowColumnOrder()
    {
        IRenderedComponent<FancyTable<Person>> cut = RenderTable();

        ClickHide(cut, "zip");
        ClickHide(cut, "city");

        Assert.Equal(["City", "Zip"], RestoreTitles(cut));
    }

    [Fact]
    public void NewColumnsInstance_KeepsHiddenColumns()
    {
        IRenderedComponent<FancyTable<Person>> cut = RenderTable();
        ClickHide(cut, "city");

        cut.Render(parameters => parameters.Add(p => p.Columns, Columns()));

        Assert.Empty(cut.FindAll("th[data-column-key='city']"));
    }
}
