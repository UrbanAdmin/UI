using UrbanAdmin.Tenant.Mobile.Core.Formatting;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 013-tenant-pagos-alertas-redesign: the previous/next arrows of the tenant Pagos. One month per step,
// across year boundaries, inside the range the tenant could already reach with the old pickers
// (January of currentYear-3 through December of currentYear+1); the arrows report the ends so the page
// can disable them instead of doing nothing silently (FR-002). The clock is injectable.
// 034-ui-flow-polish (FR-008): shared by Pagos, admin Pagos, Editar pagos and Lecturas; the optional maxMonth lowers the upper end
// (Lecturas has no readings after the current month).
public class MonthNavigator
{
    private readonly Func<DateTime> _today;
    private readonly int? _maxIndex;
    private int _index;

    public MonthNavigator(Func<DateTime>? today = null, DateTime? maxMonth = null)
    {
        _today = today ?? (() => DateTime.Now);
        _maxIndex = maxMonth is { } max ? IndexOf(max.Month, max.Year) : null;
        var now = _today();
        _index = Math.Min(IndexOf(now.Month, now.Year), MaxIndex);
    }

    public int Month => (_index % 12) + 1;
    public int Year => _index / 12;
    public string Label => $"{CarteraFormatting.MonthName(Month)} {Year}";

    public bool CanGoPrevious => _index > MinIndex;
    public bool CanGoNext => _index < MaxIndex;

    public bool Previous()
    {
        if (!CanGoPrevious)
        {
            return false;
        }

        _index--;
        return true;
    }

    public bool Next()
    {
        if (!CanGoNext)
        {
            return false;
        }

        _index++;
        return true;
    }

    // Jumps to a month; one outside the reachable range is clamped to the nearest end.
    public void Set(int month, int year) => _index = Math.Clamp(IndexOf(month, year), MinIndex, MaxIndex);

    private int MinIndex => IndexOf(1, _today().Year - 3);

    private int MaxIndex => _maxIndex ?? IndexOf(12, _today().Year + 1);

    private static int IndexOf(int month, int year) => (year * 12) + (month - 1);
}
