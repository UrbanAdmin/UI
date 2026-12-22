using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;
using UrbanAdmin.Tenant.Mobile.Tests.TestDoubles;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish US1: the view models report one ScreenState, keep shown data when a refresh
// fails, drop stale loads and use plain-language messages (FR-001..FR-007, research R8).
public class ScreenStateFlowTests
{
    private static readonly DateTime Today = new(2026, 11, 15);

    private static async Task<FakeTokenStore> SignedIn()
    {
        var tokenStore = new FakeTokenStore();
        await tokenStore.SaveTokenAsync("jwt");
        return tokenStore;
    }

    [Fact]
    public async Task Apartments_FailedLoad_ShowsErrorMessage_AndALaterSuccessClearsIt()
    {
        var api = new FakeAdminApiClient { ThrowOnGetApartments = true };
        var vm = new ApartmentsViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService());

        await vm.LoadAsync();

        Assert.Equal(ScreenState.Error, vm.State);
        Assert.Equal("No se pudieron cargar los apartamentos. Verifica tu conexión e intenta de nuevo.", vm.ErrorMessage);

        api.ThrowOnGetApartments = false;
        api.Apartments = [new ApartmentModel { Id = 1, Name = "101" }];
        await vm.LoadAsync();

        Assert.Equal(ScreenState.Content, vm.State);
        Assert.Null(vm.ErrorMessage);
        Assert.False(vm.RefreshFailed);
    }

    [Fact]
    public async Task Users_FailedLoad_ShowsErrorMessage_AndALaterSuccessClearsIt()
    {
        var api = new FakeAdminApiClient { ThrowOnGetUsers = true };
        var vm = new UsersViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService());

        await vm.LoadAsync();

        Assert.Equal(ScreenState.Error, vm.State);
        Assert.Equal("No se pudieron cargar los usuarios. Verifica tu conexión e intenta de nuevo.", vm.ErrorMessage);

        api.ThrowOnGetUsers = false;
        api.Users = [new UserModel { Id = 1, Username = "ana" }];
        await vm.LoadAsync();

        Assert.Equal(ScreenState.Content, vm.State);
        Assert.Null(vm.ErrorMessage);
    }

    [Fact]
    public async Task Apartments_LoadedWithNothing_IsEmptyWithAMessage()
    {
        var vm = new ApartmentsViewModel(new FakeAdminApiClient(), await SignedIn(), new FakeCrashDiagnosticsService());

        await vm.LoadAsync();

        Assert.Equal(ScreenState.Empty, vm.State);
        Assert.False(string.IsNullOrWhiteSpace(vm.EmptyMessage));
    }

    [Fact]
    public async Task Pagos_FailedRefreshAfterASuccessfulLoad_KeepsItems_AndReportsRefreshFailed()
    {
        var api = new FakeTenantApiClient { Pagos = [new PagoModel { Utility = "Gas" }] };
        var vm = new PagosViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);
        await vm.LoadAsync();

        api.PagosException = new HttpRequestException("offline");
        await vm.LoadAsync();

        Assert.Equal(ScreenState.Content, vm.State);
        Assert.True(vm.RefreshFailed);
        Assert.Single(vm.Items);
        Assert.Equal("Gas", vm.Items[0].Utility);
    }

    [Fact]
    public async Task Pagos_ALoadForAnOldMonthThatFinishesLate_DoesNotReplaceItems()
    {
        var octoberLoad = new TaskCompletionSource<List<PagoModel>>();
        var api = new FakeTenantApiClient
        {
            PagosHandler = (month, _) => month == 10
                ? octoberLoad.Task
                : Task.FromResult(new List<PagoModel> { new() { Utility = "Luz" } }),
        };
        var vm = new PagosViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);

        vm.Month = 10;
        var stale = vm.LoadAsync();
        vm.Month = 11;
        await vm.LoadAsync();

        octoberLoad.SetResult([new PagoModel { Utility = "Gas" }]);
        await stale;

        Assert.Equal("Luz", Assert.Single(vm.Items).Utility);
        Assert.Equal(ScreenState.Content, vm.State);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Pagos_WhileAnotherMonthLoads_IsLoading_ButARefreshOfTheSameMonthStaysContent()
    {
        var hold = new TaskCompletionSource<List<PagoModel>>();
        var holding = false;
        var api = new FakeTenantApiClient
        {
            PagosHandler = (_, _) => holding ? hold.Task : Task.FromResult(new List<PagoModel> { new() { Utility = "Gas" } }),
        };
        var vm = new PagosViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);
        await vm.LoadAsync();

        holding = true;
        var refresh = vm.LoadAsync();
        Assert.Equal(ScreenState.Content, vm.State);

        vm.Month = 10;
        var otherMonth = vm.LoadAsync();
        Assert.Equal(ScreenState.Loading, vm.State);

        hold.SetResult([new PagoModel { Utility = "Luz" }]);
        await Task.WhenAll(refresh, otherMonth);
        Assert.Equal(ScreenState.Content, vm.State);
        Assert.Equal("Luz", Assert.Single(vm.Items).Utility);
    }

    [Fact]
    public async Task Pagos_APullWhileTheSameLoadRuns_JoinsIt()
    {
        var hold = new TaskCompletionSource<List<PagoModel>>();
        var calls = 0;
        var api = new FakeTenantApiClient
        {
            PagosHandler = (_, _) =>
            {
                calls++;
                return hold.Task;
            },
        };
        var vm = new PagosViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);

        var first = vm.LoadAsync();
        var pull = vm.LoadAsync();
        hold.SetResult([new PagoModel { Utility = "Agua" }]);
        await Task.WhenAll(first, pull);

        Assert.Equal(1, calls);
        Assert.Single(vm.Items);
    }

    [Fact]
    public async Task Pagos_MissingToken_IsErrorWithTheSessionMessage()
    {
        var vm = new PagosViewModel(new FakeTenantApiClient(), new FakeTokenStore(), new FakeCrashDiagnosticsService(), () => Today);

        await vm.LoadAsync();

        Assert.Equal(ScreenState.Error, vm.State);
        Assert.Equal("Sesión no válida. Inicia sesión de nuevo.", vm.ErrorMessage);
    }

    [Fact]
    public async Task Apartments_MissingToken_IsErrorWithTheSessionMessage()
    {
        var vm = new ApartmentsViewModel(new FakeAdminApiClient(), new FakeTokenStore(), new FakeCrashDiagnosticsService());

        await vm.LoadAsync();

        Assert.Equal(ScreenState.Error, vm.State);
        Assert.Equal("Sesión no válida. Inicia sesión de nuevo.", vm.ErrorMessage);
    }

    [Fact]
    public async Task Pagos_TimedOutFirstLoad_IsError()
    {
        var api = new FakeTenantApiClient { PagosException = new TaskCanceledException("timeout") };
        var vm = new PagosViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);

        await vm.LoadAsync();

        Assert.Equal(ScreenState.Error, vm.State);
        Assert.Equal("No se pudo cargar tu información de pagos. Verifica tu conexión e intenta de nuevo.", vm.ErrorMessage);
    }

    [Fact]
    public async Task Pagos_TimedOutRefreshWithDataShown_IsContentWithRefreshFailed()
    {
        var api = new FakeTenantApiClient { Pagos = [new PagoModel { Utility = "Gas" }] };
        var vm = new PagosViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);
        await vm.LoadAsync();

        api.PagosException = new TaskCanceledException("timeout");
        await vm.LoadAsync();

        Assert.Equal(ScreenState.Content, vm.State);
        Assert.True(vm.RefreshFailed);
    }

    [Fact]
    public async Task Lecturas_FailedRefreshAfterTheAguaPeriodWasAutoSelected_KeepsTheStatement()
    {
        var api = new FakeTenantApiClient
        {
            LecturasPeriodos = [new LecturasPeriodoModel { Id = 7, StartDate = new DateTime(2026, 10, 20), EndDate = new DateTime(2026, 11, 19) }],
            Lecturas = new LecturasModel { State = "ok" },
        };
        var vm = new LecturasViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);
        await vm.LoadAsync();
        Assert.Equal(7, vm.SelectedPeriodId);

        api.ThrowOnGet = true;
        await vm.LoadAsync();

        Assert.Equal(ScreenState.Content, vm.State);
        Assert.True(vm.RefreshFailed);
        Assert.NotNull(vm.Statement);
    }

    [Fact]
    public async Task Pagos_ChangingMonthAfterAFailedRefresh_DoesNotKeepTheOldMonthsItems()
    {
        var api = new FakeTenantApiClient { Pagos = [new PagoModel { Utility = "Gas" }] };
        var vm = new PagosViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService(), () => Today);
        await vm.LoadAsync();

        api.PagosException = new HttpRequestException("offline");
        vm.Month = 10;
        await vm.LoadAsync();

        Assert.Equal(ScreenState.Error, vm.State);
        Assert.Empty(vm.Items);
    }

    // US3 (FR-025): the search and filter stay applied to the reloaded items.
    [Fact]
    public async Task ApartmentsAndUsers_Reload_KeepsTheQueryAppliedToTheNewItems()
    {
        var api = new FakeAdminApiClient { Apartments = [new ApartmentModel { Id = 1, Name = "101", Status = "Arrendado" }] };
        var apartments = new ApartmentsViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService());
        apartments.Query.Filter = "No arrendado";
        await apartments.LoadAsync();
        Assert.Empty(apartments.Result.Items);

        api.Apartments = [.. api.Apartments, new ApartmentModel { Id = 2, Name = "2", Status = "No arrendado" }];
        await apartments.LoadAsync();
        Assert.Equal(["2"], apartments.Result.Items.Select(a => a.Name));
        Assert.Equal("1 de 2", apartments.Result.CountLabel);

        api.Users = [new UserModel { Username = "admin", Role = "Admin" }, new UserModel { Username = "ana", Role = "ApartmentOwner", ApartmentId = 2 }];
        var users = new UsersViewModel(api, await SignedIn(), new FakeCrashDiagnosticsService());
        users.Query.Search = "2";
        await users.LoadAsync();
        Assert.Equal(["ana"], users.Result.Items.Select(u => u.Username));
    }
}
