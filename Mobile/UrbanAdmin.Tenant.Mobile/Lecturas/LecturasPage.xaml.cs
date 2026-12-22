using UrbanAdmin.Tenant.Mobile.Core.Formatting;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Lecturas;

// 029-tenant-mobile-lecturas: all wording, figures and state come from LecturasViewModel / Core
// (unit-tested); this page only maps them onto the approved layout. Strictly read-only (FR-008-
// equivalent) - the only gestures are the service pills, the month navigator or Periodo picker, and the header logout.
// 034-ui-flow-polish US4: also the pushed route LecturasDetalle (from a metered Pagos row), with back.
public partial class LecturasPage : ContentPage, IQueryAttributable
{
    private readonly LecturasViewModel _viewModel;

    // Guards the picker SelectedIndexChanged handlers against firing (and causing a reload loop)
    // while RenderState() itself is setting ItemsSource/SelectedIndex programmatically.
    private bool _isRendering;

    public LecturasPage(LecturasViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        MonthNav.Navigator = _viewModel.Navigator;
    }

    // LecturasDetalle?service=Gas&month=11&year=2026 (ConceptLink).
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("service", out var service) || service?.ToString() is not { Length: > 0 } serviceName
            || !query.TryGetValue("month", out var rawMonth) || !int.TryParse(rawMonth?.ToString(), out var month)
            || !query.TryGetValue("year", out var rawYear) || !int.TryParse(rawYear?.ToString(), out var year)
            || month < 1 || month > 12 || ConceptLink.For(serviceName, month, year) is null)
        {
            return; // only the metered services ConceptLink builds a link for
        }

        _viewModel.ApplyLink(serviceName, month, year);
        Header.ShowBack = true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    private async void OnAguaTapped(object? sender, EventArgs e)
    {
        if (_viewModel.SelectedService == "Agua")
        {
            return;
        }
        _viewModel.SelectedService = "Agua";
        await ReloadAsync();
    }

    private async void OnLuzTapped(object? sender, EventArgs e)
    {
        if (_viewModel.SelectedService == "Luz")
        {
            return;
        }
        _viewModel.SelectedService = "Luz";
        await ReloadAsync();
    }

    private async void OnGasTapped(object? sender, EventArgs e)
    {
        if (_viewModel.SelectedService == "Gas")
        {
            return;
        }
        _viewModel.SelectedService = "Gas";
        await ReloadAsync();
    }

    private async void OnMonthChanged(object? sender, EventArgs e) => await ReloadAsync();

    private async void OnPeriodoChanged(object? sender, EventArgs e)
    {
        if (_isRendering || PeriodoPicker.SelectedIndex < 0 || PeriodoPicker.SelectedIndex >= _viewModel.Periods.Count)
        {
            return;
        }
        _viewModel.SelectedPeriodId = _viewModel.Periods[PeriodoPicker.SelectedIndex].Id;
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
        _isRendering = true;
        try
        {
            Header.Kicker = _viewModel.HeaderKicker;
            RenderPills();
            RenderPickers();
            PeriodNoteLabel.Text = _viewModel.PeriodNote;
            PeriodNoteLabel.IsVisible = _viewModel.PeriodNote is not null;

            var state = _viewModel.State;
            States.Show(state, _viewModel.EmptyMessage, _viewModel.ErrorMessage, _viewModel.RefreshFailed);
            ContentPanel.IsVisible = state == ScreenState.Content;
            if (state == ScreenState.Content)
            {
                RenderStatement();
            }
        }
        finally
        {
            _isRendering = false;
        }
    }

    private void RenderPills()
    {
        var resources = Application.Current!.Resources;
        var accent2Deep = (Color)resources["Accent2Deep"];
        var white = (Color)resources["White"];
        var ink = (Color)resources["Ink"];

        SetPillState(AguaPillButton, _viewModel.SelectedService == "Agua", accent2Deep, white, ink);
        SetPillState(LuzPillButton, _viewModel.SelectedService == "Luz", accent2Deep, white, ink);
        SetPillState(GasPillButton, _viewModel.SelectedService == "Gas", accent2Deep, white, ink);

        var isAgua = _viewModel.SelectedService == "Agua";
        MonthNav.IsVisible = !isAgua; // Gas and Luz both use plain calendar months.
        PeriodoBorder.IsVisible = isAgua;
    }

    private static void SetPillState(Button button, bool isSelected, Color accent2Deep, Color white, Color ink)
    {
        button.BackgroundColor = isSelected ? accent2Deep : Colors.Transparent;
        button.TextColor = isSelected ? white : ink;
    }

    private void RenderPickers()
    {
        if (_viewModel.SelectedService != "Agua")
        {
            MonthNav.Render();
            return;
        }

        var labels = _viewModel.Periods
            .Select(p => $"{LecturasFormatting.FormatPeriodRange(p.StartDate, p.EndDate)} · {(p.Confirmed ? "Confirmado" : "Sin confirmar")}")
            .ToList();
        PeriodoPicker.ItemsSource = labels;
        var selectedIndex = _viewModel.Periods.FindIndex(p => p.Id == _viewModel.SelectedPeriodId);
        PeriodoPicker.SelectedIndex = selectedIndex;
    }

    private void RenderStatement()
    {
        var statement = _viewModel.Statement;
        // No breakdown line items shown - per explicit user request (2026-10-01). LecturasModel
        // still carries Breakdown (Backend/ViewModel unchanged); this page simply doesn't render it.
        TotalLabel.Text = statement?.Total is string total ? CopCurrencyFormatter.Format(total) : string.Empty;

        // Luz's legacy pipeline has no previous reading and no consumption delta - hide those
        // sub-parts entirely rather than show a blank arrow or an empty chip.
        var hasPreviousReading = !string.IsNullOrEmpty(statement?.PreviousReading);
        PreviousReadingLabel.IsVisible = hasPreviousReading;
        ArrowLabel.IsVisible = hasPreviousReading;
        PreviousReadingLabel.Text = LecturasFormatting.FormatDecimal(statement?.PreviousReading);
        CurrentReadingLabel.Text = LecturasFormatting.FormatDecimal(statement?.CurrentReading);

        var hasConsumption = !string.IsNullOrEmpty(statement?.Consumption);
        ConsumoChipBorder.IsVisible = hasConsumption;
        ConsumoLabel.Text = LecturasFormatting.FormatConsumption(statement?.Consumption, statement?.Unit);

        // No percentage exists for Luz at all - the whole share card disappears rather than
        // showing an empty "0%"/zero-width bar.
        var hasPercentage = !string.IsNullOrEmpty(statement?.Percentage);
        ShareCardBorder.IsVisible = hasPercentage;
        if (hasPercentage)
        {
            ShareLabel.Text = LecturasFormatting.FormatPercentage(statement?.Percentage);
            var pct = (double)Math.Min(100m, Math.Max(0m, ParsePercent(statement?.Percentage)));
            ShareBarTrack.ColumnDefinitions[0].Width = new GridLength(pct, GridUnitType.Star);
            ShareBarTrack.ColumnDefinitions[1].Width = new GridLength(100 - pct, GridUnitType.Star);
        }
    }

    private static decimal ParsePercent(string? value) =>
        decimal.TryParse(value, out var parsed) ? parsed * 100 : 0m;
}
