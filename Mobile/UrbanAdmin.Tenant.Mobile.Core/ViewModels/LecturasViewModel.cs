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
    private (int Month, int Year)? _aguaLinkMonth;
    private bool _keepNote;

    public LecturasViewModel(ITenantApiClient apiClient, ITokenStore tokenStore, ICrashDiagnosticsService diagnostics, Func<DateTime>? today = null)
    {
        _apiClient = apiClient;
        _tokenStore = tokenStore;
        _diagnostics = diagnostics;
        _today = today ?? (() => DateTime.Now);
        Navigator = new MonthNavigator(_today, maxMonth: _today());
    }

    public const string NoReadingsYetNote = "Todavía no hay lecturas para ese mes.";
    public const string NoConfirmedReadingNote = "Este cobro aún no tiene lectura confirmada.";

    // Agua is first, matching counter-utilities.component.ts's/payments.component.ts's own
    // services: ServiceName[] = ['Agua', 'Luz', 'Gas', ...] ordering.
    public string SelectedService { get; set; } = "Agua";

    // 034-ui-flow-polish (FR-008): Gas/Luz months come from the shared navigator, capped at the current month (no future
    // readings). Month and Year stay as plain setters over it.
    public MonthNavigator Navigator { get; }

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

    // 034-ui-flow-polish (FR-010): why the screen shows another month or period than the Pagos row asked for; null otherwise.
    public string? PeriodNote { get; private set; }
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

    // 034-ui-flow-polish (FR-009, FR-010): opened from a Pagos row. Gas/Luz go to that month (clamped, with a note, when
    // Lecturas cannot show it); Agua selects, on the next load, the period that starts in that month (027 rule).
    public void ApplyLink(string service, int month, int year)
    {
        SelectedService = service;
        PeriodNote = null;
        _keepNote = true;
        if (service == "Agua")
        {
            SelectedPeriodId = null;
            _aguaLinkMonth = (month, year);
            return;
        }

        Navigator.Set(month, year);
        if ((Navigator.Month, Navigator.Year) != (month, year))
        {
            PeriodNote = NoReadingsYetNote;
        }
    }

    public Task LoadAsync()
    {
        if (!_keepNote)
        {
            PeriodNote = null;
        }
        _keepNote = false;
        var linkMonth = _aguaLinkMonth; // cleared when this load's result is applied, so a dropped or failed load keeps it
        var (service, month, year, periodId) = (SelectedService, Month, Year, SelectedPeriodId);
        return Loader.LoadAsync(
            (service, month, year, periodId),
            async () =>
            {
                var token = await ScreenLoader.RequireTokenAsync(_tokenStore);
                await LoadHeaderAsync(token);

                if (service == "Agua")
                {
                    return await LoadAguaAsync(token, periodId, linkMonth);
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

    private async Task<Action> LoadAguaAsync(string token, long? periodId, (int Month, int Year)? linkMonth)
    {
        // The raw endpoint (GET /WaterBills) returns oldest-first; newest-first display is this
        // ViewModel's responsibility, mirroring payments.component.ts's own client-side sort.
        var periods = (await _apiClient.GetLecturasPeriodosAsync(token)).OrderByDescending(p => p.StartDate).ToList();

        // Preserve an already-selected period across a refresh; otherwise auto-select the one
        // matching the current date, else the newest - mirrors payments.component.ts's
        // applyAguaPeriod() from 028's own Periodo picker.
        var selected = periodId;
        string? note = null;
        if (linkMonth is var (month, year))
        {
            selected = periods.FirstOrDefault(p => p.StartDate.Month == month && p.StartDate.Year == year)?.Id;
            if (selected is null && periods.Count > 0)
            {
                selected = periods[0].Id;
                note = NoConfirmedReadingNote;
            }
        }
        else if (selected is null || !periods.Any(p => p.Id == selected))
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
            _aguaLinkMonth = null;
            Statement = statement;
            if (note is not null)
            {
                PeriodNote = note;
            }
        };
    }
}
