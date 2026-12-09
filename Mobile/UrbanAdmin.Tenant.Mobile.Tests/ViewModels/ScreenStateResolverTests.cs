using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish US1 (data-model.md ScreenState): every data screen shows exactly one of
// Loading / Content / Empty / Error; a failed refresh over data already shown stays Content.
public class ScreenStateResolverTests
{
    [Fact]
    public void Busy_WithNothingShown_IsLoading()
    {
        var (state, refreshFailed) = ScreenStateResolver.From(isBusy: true, hasError: false, isEmpty: true, hasStaleData: false);

        Assert.Equal(ScreenState.Loading, state);
        Assert.False(refreshFailed);
    }

    [Fact]
    public void Busy_WithDataShown_StaysContent()
    {
        var (state, refreshFailed) = ScreenStateResolver.From(isBusy: true, hasError: false, isEmpty: false, hasStaleData: true);

        Assert.Equal(ScreenState.Content, state);
        Assert.False(refreshFailed);
    }

    [Fact]
    public void Loaded_WithItems_IsContent()
    {
        var (state, refreshFailed) = ScreenStateResolver.From(isBusy: false, hasError: false, isEmpty: false, hasStaleData: true);

        Assert.Equal(ScreenState.Content, state);
        Assert.False(refreshFailed);
    }

    [Fact]
    public void Loaded_WithZeroItems_IsEmpty()
    {
        var (state, refreshFailed) = ScreenStateResolver.From(isBusy: false, hasError: false, isEmpty: true, hasStaleData: false);

        Assert.Equal(ScreenState.Empty, state);
        Assert.False(refreshFailed);
    }

    [Fact]
    public void Failed_WithNothingShown_IsError()
    {
        var (state, refreshFailed) = ScreenStateResolver.From(isBusy: false, hasError: true, isEmpty: true, hasStaleData: false);

        Assert.Equal(ScreenState.Error, state);
        Assert.False(refreshFailed);
    }

    [Fact]
    public void Failed_WithStaleData_IsContentWithRefreshFailed()
    {
        var (state, refreshFailed) = ScreenStateResolver.From(isBusy: false, hasError: true, isEmpty: false, hasStaleData: true);

        Assert.Equal(ScreenState.Content, state);
        Assert.True(refreshFailed);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, false, false, true)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, false, false)]
    [InlineData(false, true, false, true)]
    [InlineData(false, true, true, false)]
    [InlineData(false, true, true, true)]
    [InlineData(true, false, false, false)]
    [InlineData(true, false, false, true)]
    [InlineData(true, false, true, false)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, false, true)]
    [InlineData(true, true, true, false)]
    [InlineData(true, true, true, true)]
    public void EveryCombination_GivesOneDefinedState_AndRefreshFailedOnlyOverContent(bool isBusy, bool hasError, bool isEmpty, bool hasStaleData)
    {
        var (state, refreshFailed) = ScreenStateResolver.From(isBusy, hasError, isEmpty, hasStaleData);

        Assert.True(Enum.IsDefined(state));
        Assert.True(!refreshFailed || state == ScreenState.Content);
    }
}
