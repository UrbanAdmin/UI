using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.Services;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

public class ApartmentsViewModel(IAdminApiClient apiClient, ITokenStore tokenStore, ICrashDiagnosticsService diagnostics)
{
    // 034-ui-flow-polish US1: same load rules and state as every other data screen.
    private readonly ScreenLoader _loader = new(ex =>
    {
        diagnostics.LogApiError("apartments", ex.ToApiStatusCode());
        return "No se pudieron cargar los apartamentos. Verifica tu conexión e intenta de nuevo.";
    });

    public List<ApartmentModel> Items { get; private set; } = [];

    // US3 (FR-025): the query is kept across loads; Result applies it to the current Items.
    public ApartmentListQuery Query { get; } = new();
    public ListResult<ApartmentModel> Result => Query.Apply(Items);
    public bool IsBusy => _loader.IsBusy;
    public bool HasError => _loader.HasError;
    public string? ErrorMessage => _loader.ErrorMessage;

    public bool IsEmpty => !IsBusy && !HasError && Items.Count == 0;

    public ScreenState State => Resolve().State;
    public bool RefreshFailed => Resolve().RefreshFailed;
    public string EmptyMessage => "No hay apartamentos registrados.";

    private (ScreenState State, bool RefreshFailed) Resolve() =>
        ScreenStateResolver.From(IsBusy, HasError, Items.Count == 0, Items.Count > 0 && _loader.ShowsRequestedKey);

    public Task LoadAsync() =>
        _loader.LoadAsync(
            null,
            async () =>
            {
                var token = await ScreenLoader.RequireTokenAsync(tokenStore);
                var items = await apiClient.GetApartmentsAsync(token);
                return () => Items = items;
            },
            () => Items = []);
}
