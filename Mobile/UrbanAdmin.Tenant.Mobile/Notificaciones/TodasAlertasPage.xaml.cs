using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Notificaciones;

// 017-icon-only-tab-bar: the full list of alerts ("Ver todas las notificaciones"). It shares the Alertas view model
// (already loaded by the Alertas screen it was opened from), so a swipe here marks the alert read everywhere: the
// card turns flat in place and leaves the Alertas list.
// 034-ui-flow-polish US1: pull down to reload the shared list; StatePanel shows loading / empty / error.
public partial class TodasAlertasPage : ContentPage
{
    private readonly AlertasViewModel _viewModel;

    public TodasAlertasPage(AlertasViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Render();
    }

    private async void OnMarkReadRequested(object? sender, AlertCardRow card) => await _viewModel.MarkReadAsync(card);

    private async void OnRetryRequested(object? sender, EventArgs e) => await ReloadAsync();

    private async void OnRefreshing(object? sender, EventArgs e) => await ReloadAsync();

    private async Task ReloadAsync()
    {
        var load = _viewModel.LoadAsync();
        Render();

        await load;

        Refresher.IsRefreshing = false;
        Render();
    }

    private void Render()
    {
        var state = _viewModel.AllState;
        States.Show(state, _viewModel.AllEmptyMessage, _viewModel.ErrorMessage, _viewModel.AllRefreshFailed);

        var hasCards = state == ScreenState.Content;
        BindableLayout.SetItemsSource(CardsList, null);
        if (hasCards)
        {
            BindableLayout.SetItemsSource(CardsList, _viewModel.AllCards);
        }

        CardsList.IsVisible = hasCards;
        SwipeHint.IsVisible = hasCards;
    }
}
