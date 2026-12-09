using UrbanAdmin.Tenant.Mobile.Core.Formatting;
using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.Services;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 029-tenant-mobile-lecturas: the tenant's own Gas/Agua readings statement. Read-only by design
// (FR-008-equivalent): no Save/Submit method, never calls a write endpoint.
public class LecturasViewModel
{
    private readonly ITenantApiClient _apiClient;
    private readonly ITokenStore _tokenStore;
    private readonly ICrashDiagnosticsService _diagnostics;
    private readonly Func<DateTime> _today;
    private bool _perfilLoaded;

    public LecturasViewModel(ITenantApiClient apiClient, ITokenStore tokenStore, ICrashDiagnosticsService diagnostics, Func<DateTime>? today = null)
    {
        _apiClient = apiClient;
        _tokenStore = tokenStore;
        _diagnostics = diagnostics;
        _today = today ?? (() => DateTime.Now);
        var now = _today();
        Month = now.Month;
        Year = now.Year;
    }

    // Agua is first, matching counter-utilities.component.ts's/payments.component.ts's own
    // services: ServiceName[] = ['Agua', 'Luz', 'Gas', ...] ordering.
    public string SelectedService { get; set; } = "Agua";
    public int Month { get; set; }
    public int Year { get; set; }
    public List<LecturasPeriodoModel> Periods { get; private set; } = [];
    public long? SelectedPeriodId { get; set; }
    public LecturasModel? Statement { get; private set; }
    public string HeaderKicker { get; private set; } = string.Empty;

    // 034-ui-flow-polish US1: same load rules and state as every other data screen; the key is the service and the
    // month or Agua period, so a late answer for a previous choice is dropped.
    private ScreenLoader? _loaderField;
    private ScreenLoader Loader => _loaderField ??= new ScreenLoader(DescribeLoadError);

    public bool IsBusy => Loader.IsBusy;
    public bool HasError => Loader.HasError;
    public string? ErrorMessage => Loader.ErrorMessage;

    public bool IsEmpty => !HasError && !HasReading;

    private bool HasReading => Statement is not null && Statement.State != "empty";

    public ScreenState State => Resolve().State;
    public bool RefreshFailed => Resolve().RefreshFailed;
    public string EmptyMessage => $"Aún no hay lectura de {SelectedService} para {PeriodLabel}.";

    private (ScreenState State, bool RefreshFailed) Resolve() =>
        ScreenStateResolver.From(IsBusy, HasError, !HasReading, HasReading && Loader.ShowsRequestedKey);

    public string PeriodLabel
    {
        get
        {
            if (SelectedService != "Agua")
            {
                return CarteraFormatting.MonthLabel(Month, Year);
            }
            var period = Periods.FirstOrDefault(p => p.Id == SelectedPeriodId);
            return period is null ? string.Empty : LecturasFormatting.FormatPeriodRange(period.StartDate, period.EndDate);
        }
    }

    public Task LoadAsync()
    {
        var (service, month, year, periodId) = (SelectedService, Month, Year, SelectedPeriodId);
        return Loader.LoadAsync(
            (service, month, year, periodId),
            async () =>
            {
                var token = await ScreenLoader.RequireTokenAsync(_tokenStore);
                await LoadHeaderAsync(token);

                if (service == "Agua")
                {
                    return await LoadAguaAsync(token, periodId);
                }

                // Gas and Luz both use a plain month, no period list.
                var statement = await _apiClient.GetLecturasAsync(token, service, month, year, null);
                return () => Statement = statement;
            },
            () => Statement = null,
            () => (service, month, year, SelectedPeriodId));
    }

    private string DescribeLoadError(Exception ex)
    {
        var statusCode = ex.ToApiStatusCode();
        _diagnostics.LogApiError("lecturas", statusCode);
        return statusCode == 403
            ? "Tu cuenta fue desactivada. Contacta a tu administrador."
            : "No se pudo cargar tu información de lecturas. Verifica tu conexión e intenta de nuevo.";
    }

    // The header ("APTO 304 · MARÍA FERNÁNDEZ") is loaded once, same as PagosViewModel - if it
    // cannot be read the screen still works and the kicker is simply empty.
    private async Task LoadHeaderAsync(string token)
    {
        if (_perfilLoaded)
        {
            return;
        }

        try
        {
            var perfil = await _apiClient.GetPerfilAsync(token);
            HeaderKicker = TenantChargeFormatting.HeaderKicker(perfil.ApartmentNumber, perfil.OwnerName);
            _perfilLoaded = true;
        }
        catch (Exception)
        {
            HeaderKicker = string.Empty;
        }
    }

    private async Task<Action> LoadAguaAsync(string token, long? periodId)
    {
        // The raw endpoint (GET /WaterBills) returns oldest-first; newest-first display is this
        // ViewModel's responsibility, mirroring payments.component.ts's own client-side sort.
        var periods = (await _apiClient.GetLecturasPeriodosAsync(token)).OrderByDescending(p => p.StartDate).ToList();

        // Preserve an already-selected period across a refresh; otherwise auto-select the one
        // matching the current date, else the newest - mirrors payments.component.ts's
        // applyAguaPeriod() from 028's own Periodo picker.
        var selected = periodId;
        if (selected is null || !periods.Any(p => p.Id == selected))
        {
            var now = _today();
            var matching = periods.FirstOrDefault(p => p.StartDate <= now && now <= p.EndDate);
            selected = (matching ?? periods.FirstOrDefault())?.Id;
        }

        var statement = selected is null
            ? new LecturasModel { State = "empty" }
            : await _apiClient.GetLecturasAsync(token, "Agua", null, null, selected);

        return () =>
        {
            Periods = periods;
            SelectedPeriodId = selected;
            Statement = statement;
        };
    }
}
