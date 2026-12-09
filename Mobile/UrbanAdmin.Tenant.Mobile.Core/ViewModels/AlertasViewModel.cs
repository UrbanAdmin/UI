using System.Collections.ObjectModel;
using System.ComponentModel;
using UrbanAdmin.Tenant.Mobile.Core.Formatting;
using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.Services;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// One rounded card of the tenant Alertas: pure text and a kind key (due-soon | due-today | overdue |
// confirmation | announcement) - the page maps the key to the theme's dot/chip colors, no colors here.
// 017: IsUnread is true until the tenant marks the alert read (swipe or "Marcar todas"); it is observable so a
// card turns flat in place; a screen reader announces an unread card as new and offers "Marcar como leída".
public class AlertCardRow(string kind, string title, string text, string chip, string when, string key, bool isUnread) : INotifyPropertyChanged
{
    private bool _isUnread = isUnread;

    public string Kind { get; } = kind;
    public string Title { get; } = title;
    public string Text { get; } = text;
    public string Chip { get; } = chip;
    public string When { get; } = when;

    // The alert's stable key (AlertsReadTracker.KeyOf): what the phone remembers as read.
    public string Key { get; } = key;

    public bool IsUnread => _isUnread;

    public string AccessibleName => (_isUnread ? "Nuevo. " : string.Empty) + $"{Chip}. {Title}. {Text}";

    public event PropertyChangedEventHandler? PropertyChanged;

    internal void MarkRead()
    {
        if (!_isUnread)
        {
            return;
        }

        _isUnread = false;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsUnread)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AccessibleName)));
    }
}

// 013-tenant-pagos-alertas-redesign: the tenant Alertas screen. Read-only. Turns GET /tenant/alertas
// into cards, keeps the Alertas tab badge in sync (AlertsBadgeState) and keeps the app's Spanish
// load-state messages. "Now" is injectable so the relative dates ("hoy", "ayer") are testable.
public class AlertasViewModel(
    ITenantApiClient apiClient,
    ITokenStore tokenStore,
    ICrashDiagnosticsService diagnostics,
    AlertsBadgeState badge,
    AlertsReadTracker readTracker,
    Func<DateTime>? nowUtc = null)
{
    private readonly Func<DateTime> _nowUtc = nowUtc ?? (() => DateTime.UtcNow);

    // 017: Alertas lists only the alerts not read yet; AllCards (the "Ver todas las notificaciones" screen) has every alert.
    public ObservableCollection<AlertCardRow> Cards { get; } = [];
    public List<AlertCardRow> AllCards { get; private set; } = [];

    private List<AlertaModel> _items = [];

    // 034-ui-flow-polish US1: same load rules and state as every other data screen.
    private ScreenLoader? _loaderField;
    private ScreenLoader Loader => _loaderField ??= new ScreenLoader(DescribeLoadError);

    public bool IsBusy => Loader.IsBusy;
    public bool HasError => Loader.HasError;
    public string? ErrorMessage => Loader.ErrorMessage;

    public bool IsEmpty => !IsBusy && !HasError && Cards.Count == 0;

    // Drives the "Marcar todas" header action.
    public bool HasUnread => Cards.Count > 0;

    // Alertas (unread only) and Todas las alertas (every card) share this view model's load; each page asks for its
    // own state, since one can be empty while the other is not.
    public ScreenState State => Resolve(Cards.Count).State;
    public bool RefreshFailed => Resolve(Cards.Count).RefreshFailed;
    public ScreenState AllState => Resolve(AllCards.Count).State;
    public bool AllRefreshFailed => Resolve(AllCards.Count).RefreshFailed;
    public string EmptyMessage => "No tienes alertas sin leer. Aquí verás los recordatorios de pago, los pagos confirmados y los comunicados nuevos.";
    public string AllEmptyMessage => "No hay alertas por ahora.";

    private (ScreenState State, bool RefreshFailed) Resolve(int count) =>
        ScreenStateResolver.From(IsBusy, HasError, count == 0, count > 0 && Loader.ShowsRequestedKey);

    public Task LoadAsync() =>
        Loader.LoadAsync(
            null,
            async () =>
            {
                var token = await ScreenLoader.RequireTokenAsync(tokenStore);
                var alertas = await apiClient.GetAlertasAsync(token);
                var todayLocal = TenantChargeFormatting.LocalDate(_nowUtc());
                // 017: loading never marks anything read (only the tenant does, by swipe or "Marcar todas"); the badge is the
                // unread count (the server's needsActionCount is no longer used).
                var unread = (await readTracker.UnreadKeysAsync(alertas.Items)).ToHashSet();
                return () => Show(alertas.Items, todayLocal, unread);
            },
            () => Show([], default, []));

    private void Show(IReadOnlyCollection<AlertaModel> items, DateTime todayLocal, HashSet<string> unread)
    {
        _items = [.. items];
        AllCards = items
            .Select(item => ToCard(item, todayLocal, unread.Contains(AlertsReadTracker.KeyOf(item) ?? string.Empty)))
            .OfType<AlertCardRow>()
            .ToList();
        Cards.Clear();
        foreach (var card in AllCards.Where(c => c.IsUnread))
        {
            Cards.Add(card);
        }

        badge.Set(Cards.Count);
    }

    private string DescribeLoadError(Exception ex)
    {
        var statusCode = ex.ToApiStatusCode();
        diagnostics.LogApiError("alertas", statusCode);
        // A 403 means the account was deactivated (ActiveAccountAuthorizationHandler): say so
        // instead of a generic message indistinguishable from a network failure.
        return statusCode == 403
            ? "Tu cuenta fue desactivada. Contacta a tu administrador."
            : "No se pudieron cargar tus avisos. Verifica tu conexión e intenta de nuevo.";
    }

    // A swipe on an unread card: it is remembered as read, leaves the list and the badge goes down.
    public async Task MarkReadAsync(AlertCardRow card)
    {
        if (!card.IsUnread)
        {
            return;
        }

        var item = _items.FirstOrDefault(i => AlertsReadTracker.KeyOf(i) == card.Key);
        if (item is not null)
        {
            await readTracker.MarkReadAsync(item, _items);
        }

        card.MarkRead();
        Cards.Remove(card);
        badge.Set(Cards.Count);
    }

    // "Marcar todas": everything is remembered as read, the list empties and the badge goes to 0.
    public async Task MarkAllReadAsync()
    {
        await readTracker.MarkAllReadAsync(_items);
        foreach (var card in AllCards)
        {
            card.MarkRead();
        }

        Cards.Clear();
        badge.Set(0);
    }

    private static AlertCardRow? ToCard(AlertaModel item, DateTime todayLocal, bool isUnread)
    {
        var when = TenantChargeFormatting.RelativeDate(item.At, todayLocal);
        switch (item.Kind)
        {
            case "payment":
                var status = item.Status ?? string.Empty;
                return new AlertCardRow(
                    status,
                    TenantChargeFormatting.AlertTitle(item.Utility ?? string.Empty, item.Month ?? 1),
                    TenantChargeFormatting.PaymentAlertText(status, item.DueDate ?? default, item.AmountValue),
                    TenantChargeFormatting.StatusLabel(status),
                    when,
                    AlertsReadTracker.KeyOf(item) ?? string.Empty,
                    isUnread);
            case "confirmation":
                return new AlertCardRow(
                    "confirmation",
                    TenantChargeFormatting.AlertTitle(item.Utility ?? string.Empty, item.Month ?? 1),
                    TenantChargeFormatting.ConfirmationText(item.AmountValue),
                    TenantChargeFormatting.ConfirmationChip,
                    when,
                    AlertsReadTracker.KeyOf(item) ?? string.Empty,
                    isUnread);
            case "announcement":
                return new AlertCardRow(
                    "announcement",
                    item.Title ?? string.Empty,
                    item.Body ?? string.Empty,
                    TenantChargeFormatting.AnnouncementChip,
                    when,
                    AlertsReadTracker.KeyOf(item) ?? string.Empty,
                    isUnread);
            default:
                return null;
        }
    }
}
