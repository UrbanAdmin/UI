using System.ComponentModel;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Admin;

// 014-admin-pagos-first-tab: display rows for the Pagos card. All wording, ordering and totals come from
// AdminPagosMonthCard (Core, unit-tested); these classes only shape it for the bindable layouts in the XAML.

// One service name of the subtitle; the separator is part of the text so the flex row reads "Agua, Energía, Gas".
public record ServiceNameDisplay(string Text, bool IsPending);

public class PagoLineDisplay(AdminPagosServiceLine line)
{
    public string Utility { get; } = line.Utility;
    public string DeadlineText { get; } = line.DeadlineText;
    public string AmountDisplay { get; } = line.AmountDisplay;
    public string StatusLabel { get; } = line.StatusLabel;

    // "sin monto" and "Sin registrar" read as muted text; the chip kinds reuse the shared StatusChip colors.
    public bool AmountMuted { get; } = line.StatusKind == "placeholder" || line.AmountDisplay == "sin monto";

    public string ChipKind { get; } = line.StatusKind switch
    {
        "paid" => "paid",
        "pending" => "due-soon",
        _ => "not-due",
    };
}

public class ApartmentDisplay : INotifyPropertyChanged
{
    private bool _isExpanded;

    public ApartmentDisplay(AdminPagosApartmentRow row)
    {
        Title = row.Title;
        OwedDisplay = row.OwedDisplay;
        IsUpToDate = row.IsUpToDate;
        Services = row.Services
            .Select((s, i) => new ServiceNameDisplay(i < row.Services.Count - 1 ? $"{s.Name}, " : s.Name, s.IsPending))
            .ToList();
        Lines = row.Lines.Select(l => new PagoLineDisplay(l)).ToList();
    }

    public string Title { get; }
    public string OwedDisplay { get; }
    public bool IsUpToDate { get; }
    public IReadOnlyList<ServiceNameDisplay> Services { get; }
    public IReadOnlyList<PagoLineDisplay> Lines { get; }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value)
            {
                return;
            }

            _isExpanded = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExpanded)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

// 014-admin-pagos-first-tab: one page, two roles. As the first admin tab it shows the logout button in the
// header, has no back arrow and always opens on the current month; opened from a Cartera month
// ("AdminPagos?month=&year=") it starts on that month, shows a back arrow and the header "Editar" action.
// Read-only: amounts and deadlines are edited on AdminPagosEditPage (008-mobile-admin-views FR-005a/b).
public partial class AdminPagosPage : ContentPage, IQueryAttributable
{
    private readonly AdminPagosViewModel _viewModel;
    private readonly ComunicadosViewModel _comunicados;
    private readonly MonthNavigator _navigator = new();
    private bool _isPushed;
    private bool _returningFromEdit;

    public AdminPagosPage(AdminPagosViewModel viewModel, ComunicadosViewModel comunicados)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _comunicados = comunicados;
        RenderComunicadosCard();
        _navigator.Set(_viewModel.Month, _viewModel.Year);
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("month", out var rawMonth) || !query.TryGetValue("year", out var rawYear)
            || !int.TryParse(rawMonth?.ToString(), out var month) || !int.TryParse(rawYear?.ToString(), out var year)
            || month < 1 || month > 12)
        {
            return;
        }

        _isPushed = true;
        _navigator.Set(month, year);
        _viewModel.Month = _navigator.Month;
        _viewModel.Year = _navigator.Year;

        Header.Kicker = "Detalle del mes";
        Header.Title = "Pagos";
        Header.ShowBack = true;
        ComunicadosCard.IsVisible = false;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // The tab always opens on the current month, except when it is back from the edit screen
        // (which must stay on the period that was being edited).
        if (!_isPushed && !_returningFromEdit)
        {
            _viewModel.ResetToCurrentPeriod(DateTime.Now);
            _navigator.Set(_viewModel.Month, _viewModel.Year);
        }

        _returningFromEdit = false;
        await Task.WhenAll(ReloadAsync(), LoadComunicadosCountAsync());
    }

    // The card shows how many announcements are published; without the count it still opens Comunicados.
    private async Task LoadComunicadosCountAsync()
    {
        if (_isPushed)
        {
            return;
        }

        await _comunicados.LoadAsync();
        RenderComunicadosCard();
    }

    // The card is described as "Abrir comunicados"; the summary on screen is its hint, so a screen reader hears both.
    private void RenderComunicadosCard()
    {
        ComunicadosSummaryLabel.Text = _comunicados.CardSummary;
        SemanticProperties.SetHint(ComunicadosCard, _comunicados.CardSummary);
    }

    private async void OnComunicadosTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("Comunicados");

    private async void OnMonthChanged(object? sender, EventArgs e)
    {
        _viewModel.Month = _navigator.Month;
        _viewModel.Year = _navigator.Year;
        await ReloadAsync();
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        _returningFromEdit = true;
        await Shell.Current.GoToAsync($"AdminPagosEdit?month={_viewModel.Month}&year={_viewModel.Year}");
    }

    // 034-ui-flow-polish US1: Reintentar and pull-to-refresh both reload; a second one while the load runs joins it.
    private async void OnRetryRequested(object? sender, EventArgs e) => await ReloadAsync();

    private async void OnRefreshing(object? sender, EventArgs e) => await ReloadAsync();

    private void OnApartmentTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is ApartmentDisplay apartment)
        {
            apartment.IsExpanded = !apartment.IsExpanded;
        }
    }

    private async Task ReloadAsync()
    {
        RenderNavigator();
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
        ContentPanel.IsVisible = state == ScreenState.Content;
        if (state != ScreenState.Content)
        {
            return;
        }

        var card = AdminPagosMonthCard.Build(_viewModel.Items, _viewModel.Month, _viewModel.Year);
        CardTitleLabel.Text = card.Title;
        CardSummaryLabel.Text = card.Summary;
        CardTotalLabel.Text = card.TotalDisplay;
        PendingDot.IsVisible = !card.AllUpToDate;
        UpToDateDot.IsVisible = card.AllUpToDate;
        BindableLayout.SetItemsSource(ApartmentList, card.Apartments.Select(a => new ApartmentDisplay(a)).ToList());
    }

    private void RenderNavigator() => MonthNav.Navigator = _navigator;
}
