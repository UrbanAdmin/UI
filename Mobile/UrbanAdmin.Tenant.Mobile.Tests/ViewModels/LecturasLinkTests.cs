using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;
using UrbanAdmin.Tenant.Mobile.Tests.TestDoubles;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish T056 (FR-009, FR-010): Lecturas opened from a Pagos row shows that service and month; a month it cannot
// show is clamped with a note.
public class LecturasLinkTests
{
    private static readonly DateTime Today = new(2026, 11, 15);

    private static async Task<(LecturasViewModel Vm, FakeTenantApiClient Api)> BuildAsync(params LecturasPeriodoModel[] periods)
    {
        var api = new FakeTenantApiClient { LecturasPeriodos = [.. periods], Lecturas = new LecturasModel { State = "ready" } };
        var tokens = new FakeTokenStore();
        await tokens.SaveTokenAsync("fake-jwt");
        return (new LecturasViewModel(api, tokens, new FakeCrashDiagnosticsService(), () => Today), api);
    }

    private static LecturasPeriodoModel Period(long id, int startMonth, int startDay) =>
        new() { Id = id, StartDate = new DateTime(2026, startMonth, startDay), EndDate = new DateTime(2026, startMonth, startDay).AddMonths(1).AddDays(-1) };

    [Fact]
    public async Task GasLink_SetsServiceAndMonth()
    {
        var (vm, api) = await BuildAsync();

        vm.ApplyLink("Gas", 9, 2026);
        await vm.LoadAsync();

        Assert.Equal(("Gas", (int?)9, (int?)2026, (long?)null), api.LastGetLecturasArgs);
        Assert.Null(vm.PeriodNote);
        Assert.Equal((9, 2026), (vm.Navigator.Month, vm.Navigator.Year));
    }

    [Theory]
    [InlineData(12, 2027, 11, 2026)] // after the current month: Pagos reaches December of next year
    [InlineData(1, 2020, 1, 2023)]   // before the first month (guard)
    public async Task LuzLinkOutsideTheRange_ClampsAndSaysSo(int month, int year, int shownMonth, int shownYear)
    {
        var (vm, _) = await BuildAsync();

        vm.ApplyLink("Luz", month, year);
        await vm.LoadAsync();

        Assert.Equal("Luz", vm.SelectedService);
        Assert.Equal("Todavía no hay lecturas para ese mes.", vm.PeriodNote);
        Assert.Equal((shownMonth, shownYear), (vm.Month, vm.Year));
    }

    [Fact]
    public async Task AguaLink_SelectsThePeriodThatStartsInThatMonth()
    {
        // Period 2 starts 20 Sep and runs into October: it contains October but starts in September (027 rule).
        var (vm, api) = await BuildAsync(Period(1, 8, 20), Period(2, 9, 20), Period(3, 10, 20));

        vm.ApplyLink("Agua", 10, 2026);
        await vm.LoadAsync();

        Assert.Equal(3, vm.SelectedPeriodId);
        Assert.Equal(3, api.LastGetLecturasArgs?.PeriodId);
        Assert.Null(vm.PeriodNote);
    }

    [Fact]
    public async Task AguaLinkWithNoPeriodThatMonth_SelectsTheNewestAndSaysSo()
    {
        var (vm, _) = await BuildAsync(Period(1, 8, 20), Period(2, 9, 20));

        vm.ApplyLink("Agua", 11, 2026);
        await vm.LoadAsync();

        Assert.Equal(2, vm.SelectedPeriodId);
        Assert.Equal("Este cobro aún no tiene lectura confirmada.", vm.PeriodNote);
    }

    [Fact]
    public async Task TheNoteClearsWhenTheUserPicksAnotherMonth()
    {
        var (vm, _) = await BuildAsync();
        vm.ApplyLink("Gas", 12, 2027);
        await vm.LoadAsync();

        vm.Navigator.Previous();
        await vm.LoadAsync();

        Assert.Null(vm.PeriodNote);
    }

    [Fact]
    public void TheNavigatorStopsAtTheCurrentMonth()
    {
        var vm = new LecturasViewModel(new FakeTenantApiClient(), new FakeTokenStore(), new FakeCrashDiagnosticsService(), () => Today);

        Assert.False(vm.Navigator.CanGoNext);
        Assert.Equal((11, 2026), (vm.Month, vm.Year));
    }
}
