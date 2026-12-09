using UrbanAdmin.Tenant.Mobile.Core.Formatting;
using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.Services;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// Read-only, all-apartments Payments view (spec.md US4) - calls GetAdminPagosAsync for every
// apartment, defaulting to the current month/year but selectable (mirrors Angular's Mes/Año
// selectors on the admin Payments screen).
public class AdminPagosViewModel(IAdminApiClient apiClient, ITokenStore tokenStore, ICrashDiagnosticsService diagnostics)
{
    // 034-ui-flow-polish US1: same load rules and state as every other data screen (one load per month).
    private readonly ScreenLoader _loader = new(ex =>
    {
        diagnostics.LogApiError("admin-pagos", ex.ToApiStatusCode());
        return "No se pudieron cargar los pagos. Verifica tu conexión e intenta de nuevo.";
    });

    public List<AdminPagoRowModel> Items { get; private set; } = [];
    public int Month { get; set; } = DateTime.Now.Month;
    public int Year { get; set; } = DateTime.Now.Year;
    public bool IsBusy => _loader.IsBusy;
    public bool HasError => _loader.HasError;
    public string? ErrorMessage => _loader.ErrorMessage;

    public bool IsEmpty => !IsBusy && !HasError && Items.Count == 0;

    public ScreenState State => Resolve().State;
    public bool RefreshFailed => Resolve().RefreshFailed;
    public string EmptyMessage => $"No hay pagos registrados para {CarteraFormatting.MonthLabel(Month, Year).ToLowerInvariant()}.";

    private (ScreenState State, bool RefreshFailed) Resolve() =>
        ScreenStateResolver.From(IsBusy, HasError, Items.Count == 0, Items.Count > 0 && _loader.ShowsRequestedKey);

    // 014-admin-pagos-first-tab FR-010: the Pagos tab opens on the current month, not on a stale period.
    public void ResetToCurrentPeriod(DateTime now)
    {
        Month = now.Month;
        Year = now.Year;
    }

    public Task LoadAsync()
    {
        var (month, year) = (Month, Year);
        return _loader.LoadAsync(
            (month, year),
            async () =>
            {
                var token = await ScreenLoader.RequireTokenAsync(tokenStore);
                var items = await apiClient.GetAdminPagosAsync(token, apartmentId: null, month: month, year: year);
                return () => Items = items;
            },
            () => Items = []);
    }

    // Shared by the summary page's per-apartment subtotal (FR-005c, excludes Arriendo). An
    // unparseable or placeholder (null) Amount contributes 0 rather than throwing - a
    // placeholder row has nothing to add yet.
    public static decimal SumNonArriendoAmounts(IEnumerable<AdminPagoRowModel> rows) =>
        rows.Where(r => r.Utility != "Arriendo")
            .Sum(r => decimal.TryParse(r.Amount, out var amount) ? amount : 0m);
}
