using UrbanAdmin.Tenant.Mobile.Core.Formatting;
using UrbanAdmin.Tenant.Mobile.Core.Models;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 034-ui-flow-polish US3 (FR-019, FR-021, FR-023): search by number or owner, filter by status, sorted by number.
public class ApartmentListQuery
{
    public const string All = "Todos";
    public static readonly string[] Filters = [All, "Arrendado", "No arrendado"];

    public string Search { get; set; } = string.Empty;
    public string Filter { get; set; } = All;

    public bool IsActive => !string.IsNullOrWhiteSpace(Search) || Filter != All;

    public ListResult<ApartmentModel> Apply(IReadOnlyList<ApartmentModel> items)
    {
        var shown = items
            .Where(a => Filter == All || a.Status == Filter)
            .Where(a => SearchText.Matches(a.Name, Search) || SearchText.Matches(a.Owner, Search))
            .OrderBy(a => a.Name, NumberFirstComparer.Instance)
            .ToList();
        return ListResult<ApartmentModel>.From(shown, items.Count, IsActive);
    }
}

// Numbers in numeric order ("2" before "10"), then other names by text, ignoring case.
public sealed class NumberFirstComparer : IComparer<string>
{
    public static readonly NumberFirstComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        var xNumber = long.TryParse(x, out var a);
        var yNumber = long.TryParse(y, out var b);
        if (xNumber && yNumber) return a.CompareTo(b);
        if (xNumber != yNumber) return xNumber ? -1 : 1;
        return StringComparer.OrdinalIgnoreCase.Compare(x, y);
    }
}
