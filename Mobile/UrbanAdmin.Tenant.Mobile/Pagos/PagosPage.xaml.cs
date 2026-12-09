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

    private async void OnPreviousTapped(object? sender, TappedEventArgs e)
    {
        if (_viewModel.Navigator.Previous())
        {
            await ReloadAsync();
        }
    }

    private async void OnNextTapped(object? sender, TappedEventArgs e)
    {
        if (_viewModel.Navigator.Next())
        {
            await ReloadAsync();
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

    private void RenderNavigator()
    {
        MonthLabel.Text = _viewModel.MonthLabel;

        // At either end of the reachable range the arrow dims instead of doing nothing silently.
        PreviousButton.Opacity = _viewModel.Navigator.CanGoPrevious ? 1 : 0.35;
        NextButton.Opacity = _viewModel.Navigator.CanGoNext ? 1 : 0.35;
    }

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
