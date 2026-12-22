using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Admin;

// 008-mobile-admin-views T017: US2 - list of every apartment, matching the web app's Manage
// Apartments screen. Same imperative code-behind pattern as NotificacionesPage/PagosPage
// (no data-binding beyond the CollectionView's own item templates).
public partial class ApartmentsPage : ContentPage
{
    private readonly ApartmentsViewModel _viewModel;

    public ApartmentsPage(ApartmentsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        ListSearch.SetFilters(ApartmentListQuery.Filters);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    // 034-ui-flow-polish US1: Reintentar and pull-to-refresh both reload; a second one while the load runs joins it.
    private async void OnRetryRequested(object? sender, EventArgs e) => await ReloadAsync();

    private async void OnRefreshing(object? sender, EventArgs e) => await ReloadAsync();

    private async Task ReloadAsync()
    {
        var load = _viewModel.LoadAsync();
        RenderState();

        await load;

        Refresher.IsRefreshing = false;
        RenderState();
    }

    private void RenderState()
    {
        var state = _viewModel.State;
        States.Show(state, _viewModel.EmptyMessage, _viewModel.ErrorMessage, _viewModel.RefreshFailed);
        ListSearch.IsVisible = state == ScreenState.Content;
        ItemsList.IsVisible = state == ScreenState.Content;
        if (state == ScreenState.Content)
        {
            RenderList();
        }
    }

    // 034-ui-flow-polish US3: the query lives in the view model, so a reload keeps it applied (FR-025).
    private void OnQueryChanged(object? sender, EventArgs e)
    {
        _viewModel.Query.Search = ListSearch.Search;
        _viewModel.Query.Filter = ListSearch.Filter;
        RenderList();
    }

    private void RenderList()
    {
        var result = _viewModel.Result;
        var noMatches = result.EmptyKind == ListEmptyKind.NoMatches;
        ItemsList.ItemsSource = result.Items;
        ItemsList.IsVisible = !noMatches;
        ListSearch.Show(result.CountLabel, noMatches);
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("ApartmentEdit");
    }

    private async void OnApartmentSelected(object? sender, SelectionChangedEventArgs e)
    {
        ItemsList.SelectedItem = null;
        if (e.CurrentSelection.FirstOrDefault() is not ApartmentModel apartment)
        {
            return;
        }

        await Shell.Current.GoToAsync("ApartmentEdit", new Dictionary<string, object>
        {
            ["Apartment"] = apartment,
        });
    }
}
