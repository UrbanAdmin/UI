using UrbanAdmin.Tenant.Mobile.Core.Formatting;
using UrbanAdmin.Tenant.Mobile.Core.Models;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 034-ui-flow-polish US3 (FR-020, FR-021, FR-023): search by username or linked apartment number, filter by role, sorted by username.
public class UserListQuery
{
    public const string All = "Todos";
    public static readonly string[] Filters = [All, "Propietario", "Administración"];

    private static readonly Dictionary<string, string> RoleOfFilter = new()
    {
        ["Propietario"] = "ApartmentOwner",
        ["Administración"] = "Admin",
    };

    public string Search { get; set; } = string.Empty;
    public string Filter { get; set; } = All;

    public bool IsActive => !string.IsNullOrWhiteSpace(Search) || Filter != All;

    public ListResult<UserModel> Apply(IReadOnlyList<UserModel> users, IReadOnlyList<ApartmentModel> apartments)
    {
        var numberOf = apartments.ToDictionary(a => a.Id, a => a.Name);
        var shown = users
            .Where(u => Filter == All || RoleOfFilter.GetValueOrDefault(Filter) == u.Role)
            .Where(u => SearchText.Matches(u.Username, Search) ||
                        u.ApartmentId is long id && numberOf.TryGetValue(id, out var number) && SearchText.Matches(number, Search))
            .OrderBy(u => u.Username, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return ListResult<UserModel>.From(shown, users.Count, IsActive);
    }
}
