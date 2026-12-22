namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

public enum ListEmptyKind { None, NoRecords, NoMatches }

// 034-ui-flow-polish US3 (FR-022, FR-024): the shown items, "N de M" while a search or filter is active, and which empty message applies.
public record ListResult<T>(IReadOnlyList<T> Items, string CountLabel, ListEmptyKind EmptyKind)
{
    public static ListResult<T> From(IReadOnlyList<T> shown, int total, bool active) =>
        new(shown,
            active ? $"{shown.Count} de {total}" : string.Empty,
            total == 0 ? ListEmptyKind.NoRecords : shown.Count == 0 ? ListEmptyKind.NoMatches : ListEmptyKind.None);
}
