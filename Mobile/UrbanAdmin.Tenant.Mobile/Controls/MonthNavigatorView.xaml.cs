using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Controls;

// 034-ui-flow-polish US4: draws a Core MonthNavigator; the page sets Navigator, calls Render after changing it in code and reloads
// on MonthChanged.
public partial class MonthNavigatorView : ContentView
{
    private MonthNavigator _navigator = new();

    public MonthNavigatorView()
    {
        InitializeComponent();
        Render();
    }

    public event EventHandler? MonthChanged;

    public MonthNavigator Navigator
    {
        get => _navigator;
        set
        {
            _navigator = value;
            Render();
        }
    }

    public void Render()
    {
        MonthLabel.Text = _navigator.Label;

        // At either end of the reachable range the arrow dims, and says so to a screen reader, instead of doing nothing silently.
        RenderArrow(PreviousButton, _navigator.CanGoPrevious, "Mes anterior");
        RenderArrow(NextButton, _navigator.CanGoNext, "Mes siguiente");
    }

    private static void RenderArrow(Border arrow, bool enabled, string description)
    {
        arrow.Opacity = enabled ? 1 : 0.35;
        SemanticProperties.SetDescription(arrow, enabled ? description : $"{description}, no disponible");
    }

    private void OnPreviousTapped(object? sender, TappedEventArgs e) => Move(_navigator.Previous());

    private void OnNextTapped(object? sender, TappedEventArgs e) => Move(_navigator.Next());

    private void Move(bool moved)
    {
        if (!moved)
        {
            return;
        }

        Render();
        MonthChanged?.Invoke(this, EventArgs.Empty);
    }
}
