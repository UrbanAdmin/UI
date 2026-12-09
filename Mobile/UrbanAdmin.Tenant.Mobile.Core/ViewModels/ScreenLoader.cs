using UrbanAdmin.Tenant.Mobile.Core.Services;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 034-ui-flow-polish US1: the load rules every data screen shares, kept in one place.
// - One load per key at a time: a pull-to-refresh or Reintentar while the same load runs joins it (FR-007).
// - A load that finishes after a newer one started (the month/service changed) drops its result (LoadGate).
// - A failure keeps the data already shown for the same key (the page shows Content + RefreshFailed, FR-006);
//   a failure for a different key clears it, so an old month's rows never sit under a new month's label.
// - A missing token is the session message, never the generic connection text (research R8).
// The view model's fetch returns an "apply" action, run only when the load is still current.
public sealed class ScreenLoader(Func<Exception, string> describeError)
{
    public const string NoSession = "Sesión no válida. Inicia sesión de nuevo.";

    private readonly LoadGate _gate = new();
    private Task? _running;
    private object? _runningKey;
    private object? _shownKey;
    private bool _hasShown;

    public bool IsBusy => _gate.IsRunning;

    // True when what is on screen belongs to the key last requested: only then is it "stale data" worth keeping
    // during a refresh (a different month loading shows Loading, not the previous month's rows).
    public bool ShowsRequestedKey => _hasShown && Equals(_shownKey, _runningKey);
    public bool HasError { get; private set; }
    public string? ErrorMessage { get; private set; }

    public static async Task<string> RequireTokenAsync(ITokenStore tokenStore) =>
        await tokenStore.GetTokenAsync() ?? throw new SessionMissingException();

    // shownKey (optional) gives the key of what apply() put on screen when the load resolved it, e.g. Lecturas
    // auto-selecting the current Agua period on the first load; by default it is the requested key.
    public Task LoadAsync(object? key, Func<Task<Action>> fetch, Action clearShown, Func<object?>? shownKey = null)
    {
        if (_running is { IsCompleted: false } && Equals(key, _runningKey))
        {
            return _running;
        }

        _runningKey = key;
        _running = RunAsync(key, fetch, clearShown, shownKey);
        return _running;
    }

    private async Task RunAsync(object? key, Func<Task<Action>> fetch, Action clearShown, Func<object?>? shownKey)
    {
        var ticket = _gate.Begin();
        try
        {
            var apply = await fetch();
            if (_gate.IsCurrent(ticket))
            {
                apply();
                HasError = false;
                ErrorMessage = null;
                _shownKey = shownKey is null ? key : shownKey();
                _hasShown = true;
            }
        }
        catch (SessionMissingException)
        {
            Fail(ticket, key, NoSession, clearShown);
        }
        catch (Exception ex)
        {
            Fail(ticket, key, describeError(ex), clearShown);
        }
        finally
        {
            _gate.End(ticket);
        }
    }

    private void Fail(int ticket, object? key, string message, Action clearShown)
    {
        if (!_gate.IsCurrent(ticket))
        {
            return;
        }

        HasError = true;
        ErrorMessage = message;
        if (_hasShown && !Equals(key, _shownKey))
        {
            clearShown();
            _hasShown = false;
            _shownKey = null;
        }
    }
}

// Thrown by ScreenLoader.RequireTokenAsync when no session is stored.
public sealed class SessionMissingException() : Exception("No stored session token.");
