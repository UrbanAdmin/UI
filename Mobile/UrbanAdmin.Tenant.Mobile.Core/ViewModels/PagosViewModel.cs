using UrbanAdmin.Tenant.Mobile.Core.Formatting;
using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.Services;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// Read-only by design (FR-008): this view model exposes no Save/Submit
// method and never calls a write endpoint - Pagos only ever loads data.
//
// 013-tenant-pagos-alertas-redesign: month arrows (Navigator) instead of the Mes/Año pickers, the
// "Pendiente este mes" summary, the timeline rows and the header kicker. "Today" is injectable.
public class PagosViewModel(
    ITenantApiClient apiClient,
    ITokenStore tokenStore,
    ICrashDiagnosticsService diagnostics,
    Func<DateTime>? today = null)
{
    private bool _perfilLoaded;

    // Defaults to the current month, moved by the page's previous/next arrows (Navigator). Month and
    // Year stay settable so existing callers (and the 009 tests) keep working; they delegate to it.
    public MonthNavigator Navigator { get; } = new(today);

    public int Month
    {
        get => Navigator.Month;
        set => Navigator.Set(value, Navigator.Year);
    }

    public int Year
    {
        get => Navigator.Year;
        set => Navigator.Set(Navigator.Month, value);
    }

    public string MonthLabel => Navigator.Label;

    public List<PagoModel> Items { get; private set; } = [];
    public List<PagoTimelineRow> Rows { get; private set; } = [];
    public string HeaderKicker { get; private set; } = string.Empty;

    // 034-ui-flow-polish US1: loads go through ScreenLoader (one per month, stale months dropped, data kept
    // when a refresh of the same month fails).
    private readonly ScreenLoader _loader = new(ex => DescribeError(ex, diagnostics));

    public bool IsBusy => _loader.IsBusy;
    public bool HasError => _loader.HasError;
    public string? ErrorMessage => _loader.ErrorMessage;

    // US3 Acceptance Scenario 3: nothing pending shows a clear "nothing due"
    // state rather than an empty-looking error.
    public bool IsEmpty => !IsBusy && !HasError && Items.Count == 0;

    public ScreenState State => Resolve().State;
    public bool RefreshFailed => Resolve().RefreshFailed;
    public string EmptyMessage => "Este mes no tiene conceptos registrados.";

    private (ScreenState State, bool RefreshFailed) Resolve() =>
        ScreenStateResolver.From(IsBusy, HasError, Items.Count == 0, Items.Count > 0 && _loader.ShowsRequestedKey);

    // The dark "PENDIENTE ESTE MES" card: the unpaid charges' amounts (a charge with no amount adds 0
    // but is still counted) and how many there are.
    public decimal PendingTotal => Items.Where(p => !p.Paid).Sum(p => p.AmountValue ?? 0m);
    public string PendingTotalDisplay => CopCurrencyFormatter.Format(PendingTotal);
    public int PendingCount => Items.Count(p => !p.Paid);
    public bool IsUpToDate => PendingCount == 0;

    public string SummaryHint => PendingCount switch
    {
        0 => "Estás al día este mes.",
        1 => "1 concepto por pagar",
        _ => $"{PendingCount} conceptos por pagar",
    };

    public Task LoadAsync()
    {
        var (month, year) = (Month, Year);
        return _loader.LoadAsync(
            (month, year),
            async () =>
            {
                var token = await ScreenLoader.RequireTokenAsync(tokenStore);
                await LoadHeaderAsync(token);
                var items = await apiClient.GetPagosAsync(token, month, year);
                return () =>
                {
                    Items = items;
                    Rows = PagosTimelineRows.Build(items, month, year);
                };
            },
            () =>
            {
                Items = [];
                Rows = [];
            });
    }

    private static string DescribeError(Exception ex, ICrashDiagnosticsService diagnostics)
    {
        // US2/FR-005: a non-crashing API failure is still recorded as a
        // diagnostic event, even though HasError already handles the UI side.
        var statusCode = ex.ToApiStatusCode();
        diagnostics.LogApiError("pagos", statusCode);
        // A 403 means ActiveAccountAuthorizationHandler revoked this account (the
        // apartment's Status was set to "No arrendado") - tell the tenant that specifically
        // instead of a generic message indistinguishable from a network failure.
        return statusCode == 403
            ? "Tu cuenta fue desactivada. Contacta a tu administrador."
            : "No se pudo cargar tu información de pagos. Verifica tu conexión e intenta de nuevo.";
    }

    // The header ("APTO 502 · LAURA GÓMEZ") is loaded once; if it cannot be read the page still works
    // and the kicker is simply empty.
    private async Task LoadHeaderAsync(string token)
    {
        if (_perfilLoaded)
        {
            return;
        }

        try
        {
            var perfil = await apiClient.GetPerfilAsync(token);
            HeaderKicker = TenantChargeFormatting.HeaderKicker(perfil.ApartmentNumber, perfil.OwnerName);
            _perfilLoaded = true;
        }
        catch (Exception)
        {
            HeaderKicker = string.Empty;
        }
    }
}
