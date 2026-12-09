using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Controls;

// 034-ui-flow-polish US1: maps a ScreenState onto the shared loading / empty / error look. No decisions here: the
// state, the messages and RefreshFailed all come from the view model (Core, unit-tested).
public partial class StatePanel : ContentView
{
    public static readonly BindableProperty StateProperty =
        BindableProperty.Create(nameof(State), typeof(ScreenState), typeof(StatePanel), ScreenState.Loading, propertyChanged: OnChanged);

    public static readonly BindableProperty EmptyMessageProperty =
        BindableProperty.Create(nameof(EmptyMessage), typeof(string), typeof(StatePanel), string.Empty, propertyChanged: OnChanged);

    // Optional heading above the empty message ("Todo en orden"); a fixed text, so pages set it in XAML.
    public static readonly BindableProperty EmptyTitleProperty =
        BindableProperty.Create(nameof(EmptyTitle), typeof(string), typeof(StatePanel), string.Empty, propertyChanged: OnChanged);

    public static readonly BindableProperty ErrorMessageProperty =
        BindableProperty.Create(nameof(ErrorMessage), typeof(string), typeof(StatePanel), string.Empty, propertyChanged: OnChanged);

    public static readonly BindableProperty RefreshFailedProperty =
        BindableProperty.Create(nameof(RefreshFailed), typeof(bool), typeof(StatePanel), false, propertyChanged: OnChanged);

    public StatePanel()
    {
        InitializeComponent();
        Render();
    }

    public event EventHandler? RetryRequested;

    public ScreenState State
    {
        get => (ScreenState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public string EmptyMessage
    {
        get => (string)GetValue(EmptyMessageProperty);
        set => SetValue(EmptyMessageProperty, value);
    }

    public string EmptyTitle
    {
        get => (string)GetValue(EmptyTitleProperty);
        set => SetValue(EmptyTitleProperty, value);
    }

    public string ErrorMessage
    {
        get => (string)GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    public bool RefreshFailed
    {
        get => (bool)GetValue(RefreshFailedProperty);
        set => SetValue(RefreshFailedProperty, value);
    }

    // One call per render from the page: the four inputs of the view model at once.
    public void Show(ScreenState state, string? emptyMessage, string? errorMessage, bool refreshFailed)
    {
        _batching = true;
        try
        {
            EmptyMessage = emptyMessage ?? string.Empty;
            ErrorMessage = errorMessage ?? string.Empty;
            RefreshFailed = refreshFailed;
            State = state;
        }
        finally
        {
            _batching = false;
        }

        Render();
    }

    private bool _batching;
    private ScreenState? _announcedState;
    private string? _announcedError;

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((StatePanel)bindable).Render();

    private void Render()
    {
        if (Spinner is null || _batching)
        {
            return;
        }

        var state = State;
        Spinner.IsVisible = Spinner.IsRunning = state == ScreenState.Loading;
        EmptyCard.IsVisible = state == ScreenState.Empty;
        EmptyLabel.Text = EmptyMessage;
        EmptyTitleLabel.Text = EmptyTitle;
        EmptyTitleLabel.IsVisible = !string.IsNullOrWhiteSpace(EmptyTitle);
        ErrorBox.IsVisible = state == ScreenState.Error;
        ErrorLabel.Text = ErrorMessage;
        RefreshFailedBanner.IsVisible = state == ScreenState.Content && RefreshFailed;
        IsVisible = state != ScreenState.Content || RefreshFailed;

        // A screen reader hears a new error once, not on every re-render of the same one.
        if (state == ScreenState.Error && !string.IsNullOrEmpty(ErrorMessage)
            && (_announcedState != state || _announcedError != ErrorMessage))
        {
            SemanticScreenReader.Announce(ErrorMessage);
        }

        _announcedState = state;
        _announcedError = state == ScreenState.Error ? ErrorMessage : null;
    }

    private void OnRetryClicked(object? sender, EventArgs e) => RetryRequested?.Invoke(this, EventArgs.Empty);
}
