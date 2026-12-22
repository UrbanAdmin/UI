using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Admin;

// Display-only row for the CollectionView - joins UserModel with the loaded apartments list
// to show the apartment number instead of a raw id, matching Angular's
// manage-users.component.ts (apartmentNumber()).
public record UserListRow(string Username, string RoleLabel, string ApartmentLabel, UserModel User);

// 008-mobile-admin-views T029: US3 - list of every user, matching the web app's Manage Users
// screen. Same imperative code-behind pattern as ApartmentsPage.
public partial class UsersPage : ContentPage
{
    private readonly UsersViewModel _viewModel;

    public UsersPage(UsersViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        ListSearch.SetFilters(UserListQuery.Filters);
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
        ItemsList.ItemsSource = result.Items.Select(ToRow).ToList();
        ItemsList.IsVisible = !noMatches;
        ListSearch.Show(result.CountLabel, noMatches);
    }

    private UserListRow ToRow(UserModel user)
    {
        var roleLabel = user.Role == "Admin" ? "Administrador" : "Arrendatario";
        var apartmentLabel = user.ApartmentId is long apartmentId
            ? _viewModel.Apartments.FirstOrDefault(a => a.Id == apartmentId)?.Name ?? "—"
            : "—";
        return new UserListRow(user.Username, roleLabel, apartmentLabel, user);
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("UserEdit");
    }

    private async void OnUserSelected(object? sender, SelectionChangedEventArgs e)
    {
        ItemsList.SelectedItem = null;
        if (e.CurrentSelection.FirstOrDefault() is not UserListRow row)
        {
            return;
        }

        await Shell.Current.GoToAsync("UserEdit", new Dictionary<string, object>
        {
            ["User"] = row.User,
        });
    }
}
