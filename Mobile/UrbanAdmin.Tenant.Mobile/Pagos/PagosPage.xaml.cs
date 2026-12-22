using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Pagos;

// 013-tenant-pagos-alertas-redesign: all wording, dates, totals and status keys come from
// PagosViewModel / Core (unit-tested); this page only maps them onto the approved layout. It stays
// strictly read-only (FR-008) - the only gestures are the month arrows and the header logout.
public partial class PagosPage : ContentPage
{
    private readonly PagosViewModel _viewModel;
    private readonly AlertsBadgeService _badgeService;

    public PagosPage(PagosViewModel viewModel, AlertsBadgeService badgeService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _badgeService = badgeService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();

        // Keeps the Alertas tab badge fresh even if the tenant has not opened Alertas yet.
        await _badgeService.RefreshAsync();
    }

    private async void OnMonthChanged(object? sender, EventArgs e) => await ReloadAsync();

    // 034-ui-flow-polish US4: a metered row opens Lecturas for its service and month, pushed with back (rows without a link do nothing).
    private async void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is PagoTimelineRow { Link: { } link })
        {
            await Shell.Current.GoToAsync(link.Route);
        }
    }

    // 034-ui-flow-polish US1: Reintentar and pull-to-refresh both reload; a second one while the load runs joins it.
    private async void OnRetryRequested(object? sender, EventArgs e) => await ReloadAsync();

    private async void OnRefreshing(object? sender, EventArgs e) => await ReloadAsync();

    private async Task ReloadAsync()
    {
        RenderNavigator();
        var load = _viewModel.LoadAsync();
        RenderState();

        await load;

        Refresher.IsRefreshing = false;
        RenderState();
    }

    private void RenderNavigator() => MonthNav.Navigator = _viewModel.Navigator;

    private void RenderState()
    {
        Header.Kicker = _viewModel.HeaderKicker;
        RenderNavigator();

        var state = _viewModel.State;
        States.Show(state, _viewModel.EmptyMessage, _viewModel.ErrorMessage, _viewModel.RefreshFailed);
        ContentPanel.IsVisible = state == ScreenState.Content;
        if (state != ScreenState.Content)
        {
            return;
        }

        TotalLabel.Text = _viewModel.PendingTotalDisplay;
        HintLabel.Text = _viewModel.SummaryHint;
        BindableLayout.SetItemsSource(TimelineList, _viewModel.Rows);
    }
}
