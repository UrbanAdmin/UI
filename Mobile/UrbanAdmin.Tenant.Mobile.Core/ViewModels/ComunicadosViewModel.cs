using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.Services;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 013-tenant-pagos-alertas-redesign slice C: the administrator's announcements list (newest first,
// as the server sends it), with the app's loading / empty / error-with-retry states (FR-015).
public class ComunicadosViewModel(IAdminApiClient apiClient, ITokenStore tokenStore, ICrashDiagnosticsService diagnostics)
{
    private bool _loaded;

    // 034-ui-flow-polish US1: same load rules and state as every other data screen.
    private readonly ScreenLoader _loader = new(ex =>
    {
        diagnostics.LogApiError("comunicados", ex.ToApiStatusCode());
        return "No se pudieron cargar los comunicados. Verifica tu conexión e intenta de nuevo.";
    });

    public List<ComunicadoModel> Items { get; private set; } = [];
    public bool IsBusy => _loader.IsBusy;
    public bool HasError => _loader.HasError;
    public string? ErrorMessage => _loader.ErrorMessage;

    public bool IsEmpty => !IsBusy && !HasError && Items.Count == 0;

    public ScreenState State => Resolve().State;
    public bool RefreshFailed => Resolve().RefreshFailed;
    public string EmptyMessage => "Escribe un aviso para todos los inquilinos: mantenimientos, cambios de tarifa o cortes de servicio. Aparece en su pestaña Alertas.";

    private (ScreenState State, bool RefreshFailed) Resolve() =>
        ScreenStateResolver.From(IsBusy, HasError, Items.Count == 0, Items.Count > 0 && _loader.ShowsRequestedKey);

    // 034-ui-flow-polish (FR-012): the subtitle of the Comunicados card on the admin Pagos tab; no count until a load succeeds.
    public string CardSummary => _loaded && !HasError
        ? $"{Items.Count} {(Items.Count == 1 ? "publicado" : "publicados")} · avisos para los propietarios"
        : "Avisos para los propietarios";

    public Task LoadAsync() =>
        _loader.LoadAsync(
            null,
            async () =>
            {
                var token = await ScreenLoader.RequireTokenAsync(tokenStore);
                var items = await apiClient.GetComunicadosAsync(token);
                return () =>
                {
                    Items = items;
                    _loaded = true;
                };
            },
            () => Items = []);
}
