namespace UrbanAdmin.Tenant.Mobile.Controls;

// 034-ui-flow-polish US3: raises QueryChanged when the search text or the filter changes; the page applies the query (Core)
// and calls Show with the result's count label and whether nothing matched.
public partial class ListSearchBar : ContentView
{
    private const string AllFilter = "Todos";
    private readonly List<Button> _pills = [];

    public ListSearchBar()
    {
        InitializeComponent();
    }

    public event EventHandler? QueryChanged;

    public string Search => SearchBox.Text ?? string.Empty;

    public string Filter { get; private set; } = AllFilter;

    public string Placeholder
    {
        get => SearchBox.Placeholder;
        set => SearchBox.Placeholder = value;
    }

    public string SearchDescription
    {
        get => SemanticProperties.GetDescription(SearchBox);
        set => SemanticProperties.SetDescription(SearchBox, value);
    }

    public string NoMatchesMessage
    {
        get => NoMatchesText.Text;
        set => NoMatchesText.Text = value;
    }

    public void SetFilters(IEnumerable<string> filters)
    {
        FilterRow.Children.Clear();
        _pills.Clear();
        foreach (var filter in filters)
        {
            var pill = new Button { Text = filter, Style = (Style)Application.Current!.Resources["ButtonSecondary"], Padding = new Thickness(14, 8), MinimumHeightRequest = 44, Margin = new Thickness(0, 0, 8, 8) };
            pill.Clicked += (_, _) => SelectFilter(filter);
            _pills.Add(pill);
            FilterRow.Children.Add(pill);
        }
        RenderPills();
    }

    public void Show(string countLabel, bool noMatches)
    {
        CountText.Text = countLabel;
        CountText.IsVisible = countLabel.Length > 0;
        NoMatchesPanel.IsVisible = noMatches;
    }

    private void SelectFilter(string filter)
    {
        Filter = filter;
        RenderPills();
        QueryChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e) => QueryChanged?.Invoke(this, EventArgs.Empty);

    private void OnClearClicked(object? sender, EventArgs e)
    {
        Filter = AllFilter;
        RenderPills();
        if (Search.Length > 0)
        {
            SearchBox.Text = string.Empty; // raises QueryChanged through OnSearchChanged
        }
        else
        {
            QueryChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // The selected pill like Lecturas' service pills: filled accent with white text; the others keep the style.
    private void RenderPills()
    {
        var resources = Application.Current!.Resources;
        foreach (var pill in _pills)
        {
            var selected = pill.Text == Filter;
            if (selected)
            {
                pill.BackgroundColor = (Color)resources["Accent2Deep"];
                pill.TextColor = (Color)resources["White"];
            }
            else
            {
                // Back to ButtonSecondary, whose text follows light and dark mode.
                pill.ClearValue(Button.BackgroundColorProperty);
                pill.ClearValue(Button.TextColorProperty);
            }
            SemanticProperties.SetDescription(pill, selected ? $"Filtro {pill.Text}, seleccionado" : $"Filtro {pill.Text}");
        }
    }
}
