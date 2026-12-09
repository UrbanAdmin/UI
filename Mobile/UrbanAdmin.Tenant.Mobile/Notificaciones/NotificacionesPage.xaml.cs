using System.Collections.Specialized;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Notificaciones;

// 013-tenant-pagos-alertas-redesign / 017-icon-only-tab-bar: the tenant Alertas screen. Every word, date and status
// comes from AlertasViewModel / Core (unit-tested); this page maps the unread cards onto the approved layout, reacts
// to the swipe ("Leída"), the header action "Marcar todas" and the link to the full list. Opening the screen never
// marks anything read. AlertasViewModel also keeps the Alertas tab badge (the unread count) in sync.
public partial class NotificacionesPage : ContentPage
{
    private readonly AlertasViewModel _viewModel;

    public NotificacionesPage(AlertasViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;

        // The unread list changes in place when a card is marked read; the page keeps its states in step.
        BindableLayout.SetItemsSource(CardsList, _viewModel.Cards);
        _viewModel.Cards.CollectionChanged += OnCardsChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    // 034-ui-flow-polish US1: Reintentar and pull-to-refresh both reload; a second one while the load runs joins it.
    private async void OnRetryRequested(object? sender, EventArgs e) => await ReloadAsync();

    private async void OnRefreshing(object? sender, EventArgs e) => await ReloadAsync();

    private async void OnMarkReadRequested(object? sender, AlertCardRow card) => await _viewModel.MarkReadAsync(card);

    private async void OnMarkAllClicked(object? sender, EventArgs e) => await _viewModel.MarkAllReadAsync();

    private async void OnSeeAllClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("TodasAlertas");

    private void OnCardsChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(ShowLoadedState);

    private async Task ReloadAsync()
    {
        var load = _viewModel.LoadAsync();
        ShowLoadedState();

        await load;

        Refresher.IsRefreshing = false;
        ShowLoadedState();
    }

    // Unread cards (or the friendly empty state), the header action while something is unread, and the link to the
    // full list, which is always there once the alerts have loaded (Content or Empty).
    private void ShowLoadedState()
    {
        var state = _viewModel.State;
        States.Show(state, _viewModel.EmptyMessage, _viewModel.ErrorMessage, _viewModel.RefreshFailed);

        var hasCards = state == ScreenState.Content;
        CardsList.IsVisible = hasCards;
        SwipeHint.IsVisible = hasCards;
        SeeAllButton.IsVisible = hasCards || state == ScreenState.Empty;
        Header.ActionText = hasCards && _viewModel.HasUnread ? "Marcar todas" : string.Empty;
    }
}
