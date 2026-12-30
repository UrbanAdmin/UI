using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish US3 (FR-020..FR-024): user search (username, linked apartment), role filter, sort, count and empty kind.
public class UserListQueryTests
{
    private static readonly string Owner502 = TestValues.Name("owner502");
    private static readonly string Admin = TestValues.Name("admin");
    private static readonly string Beatriz = TestValues.Name("Beatriz");

    private static readonly List<ApartmentModel> Apartments = [new() { Id = 1, Name = "502" }, new() { Id = 2, Name = "101" }];

    private static readonly List<UserModel> All =
    [
        new() { Username = Owner502, Role = "ApartmentOwner", ApartmentId = 1 },
        new() { Username = Admin, Role = "Admin" },
        new() { Username = Beatriz, Role = "ApartmentOwner", ApartmentId = 2 },
    ];

    private static List<string> Names(ListResult<UserModel> r) => r.Items.Select(u => u.Username).ToList();

    [Fact]
    public void NoSearchOrFilter_ShowsAllSortedByUsernameIgnoringCase()
    {
        var result = new UserListQuery().Apply(All, Apartments);

        Assert.Equal([Admin, Beatriz, Owner502], Names(result));
        Assert.Equal("", result.CountLabel);
    }

    [Fact]
    public void SearchesByUsernameAndByLinkedApartmentNumber()
    {
        Assert.Equal([Beatriz], Names(new UserListQuery { Search = "beat" }.Apply(All, Apartments)));
        Assert.Equal([Beatriz], Names(new UserListQuery { Search = "101" }.Apply(All, Apartments)));
    }

    [Fact]
    public void RoleFilter_PropietarioAndAdministracion_WithTheCount()
    {
        var owners = new UserListQuery { Filter = "Propietario" }.Apply(All, Apartments);
        Assert.Equal([Beatriz, Owner502], Names(owners));
        Assert.Equal("2 de 3", owners.CountLabel);
        Assert.Equal([Admin], Names(new UserListQuery { Filter = "Administración" }.Apply(All, Apartments)));
    }

    [Fact]
    public void EmptyKind_TellsNoRecordsFromNoMatches()
    {
        Assert.Equal(ListEmptyKind.NoRecords, new UserListQuery().Apply([], Apartments).EmptyKind);
        Assert.Equal(ListEmptyKind.NoMatches, new UserListQuery { Search = "zzz" }.Apply(All, Apartments).EmptyKind);
    }
}
