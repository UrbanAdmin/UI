using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish US3 (FR-019, FR-021..FR-024): apartment search, status filter, sort, count and empty kind.
public class ApartmentListQueryTests
{
    private static ApartmentModel Apt(string name, string owner, string status = "Arrendado") =>
        new() { Name = name, Owner = owner, Status = status };

    private static readonly List<ApartmentModel> All =
    [
        Apt("502", "Laura Gómez"),
        Apt("10", "Ana Pérez"),
        Apt("2", "", "No arrendado"),
        Apt("101", "Pedro Ruiz", "No arrendado"),
        Apt("Local A", "Tienda"),
    ];

    private static List<string> Names(ListResult<ApartmentModel> r) => r.Items.Select(a => a.Name).ToList();

    [Fact]
    public void NoSearchOrFilter_ShowsAllSortedByNumberThenText_WithNoCount()
    {
        var result = new ApartmentListQuery().Apply(All);

        Assert.Equal(["2", "10", "101", "502", "Local A"], Names(result));
        Assert.Equal("", result.CountLabel);
        Assert.Equal(ListEmptyKind.None, result.EmptyKind);
    }

    [Fact]
    public void SearchesByNumberAndByOwner_SkippingABlankOwner()
    {
        Assert.Equal(["10", "101"], Names(new ApartmentListQuery { Search = "10" }.Apply(All)));
        Assert.Equal(["502"], Names(new ApartmentListQuery { Search = "gomez" }.Apply(All)));
    }

    [Fact]
    public void FilterAndSearchCombine_AndTheCountShowsShownOfTotal()
    {
        var filtered = new ApartmentListQuery { Filter = "No arrendado" }.Apply(All);
        Assert.Equal(["2", "101"], Names(filtered));
        Assert.Equal("2 de 5", filtered.CountLabel);

        var both = new ApartmentListQuery { Filter = "No arrendado", Search = "ruiz" }.Apply(All);
        Assert.Equal(["101"], Names(both));
        Assert.Equal("1 de 5", both.CountLabel);
        Assert.Equal(["10", "502", "Local A"], Names(new ApartmentListQuery { Filter = "Arrendado" }.Apply(All)));
    }

    [Fact]
    public void TheOrderIsStableAcrossRepeatedApply()
    {
        var query = new ApartmentListQuery();
        Assert.Equal(Names(query.Apply(All)), Names(query.Apply(Enumerable.Reverse(All).ToList())));
    }

    [Fact]
    public void EmptyKind_TellsNoRecordsFromNoMatches()
    {
        Assert.Equal(ListEmptyKind.NoRecords, new ApartmentListQuery().Apply([]).EmptyKind);
        Assert.Equal(ListEmptyKind.NoRecords, new ApartmentListQuery { Search = "x" }.Apply([]).EmptyKind);
        var none = new ApartmentListQuery { Search = "zzz" }.Apply(All);
        Assert.Equal(ListEmptyKind.NoMatches, none.EmptyKind);
        Assert.Equal("0 de 5", none.CountLabel);
    }
}
