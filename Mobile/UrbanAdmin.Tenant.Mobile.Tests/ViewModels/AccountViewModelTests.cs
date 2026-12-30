using UrbanAdmin.Tenant.Mobile.Core.ViewModels;
using UrbanAdmin.Tenant.Mobile.Tests.TestDoubles;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

public class AccountViewModelTests
{
    private static readonly string TenantName = TestValues.Name("owner502");
    private static readonly string AdminName = TestValues.Name("admin");

    [Fact]
    public async Task LogoutAsync_ClearsTheSessionToken()
    {
        var tokenStore = new FakeTokenStore();
        await tokenStore.SaveTokenAsync("fake-jwt");
        var biometricStore = new FakeBiometricCredentialStore();
        var vm = new AccountViewModel(tokenStore, biometricStore, new FakeTenantApiClient());

        await vm.LogoutAsync();

        Assert.Null(await tokenStore.GetTokenAsync());
    }

    // FR-003/SC-004: logging out is a full end to the device's signed-in state, not just the
    // session token - a lost/borrowed device must never still be able to sign back in via a
    // leftover fingerprint credential after a logout.
    [Fact]
    public async Task LogoutAsync_AlsoClearsTheBiometricCredential()
    {
        var tokenStore = new FakeTokenStore();
        var biometricStore = new FakeBiometricCredentialStore();
        await biometricStore.SaveCredentialAsync("ana", "hunter2");
        var vm = new AccountViewModel(tokenStore, biometricStore, new FakeTenantApiClient());

        await vm.LogoutAsync();

        Assert.Null(await biometricStore.GetCredentialAsync());
    }

    [Fact]
    public async Task LogoutAsync_ClearingTheBiometricCredentialIsANoOpWhenNoneWasEverStored()
    {
        var tokenStore = new FakeTokenStore();
        await tokenStore.SaveTokenAsync("fake-jwt");
        var biometricStore = new FakeBiometricCredentialStore();
        var vm = new AccountViewModel(tokenStore, biometricStore, new FakeTenantApiClient());

        await vm.LogoutAsync();

        Assert.Null(await tokenStore.GetTokenAsync());
        Assert.Null(await biometricStore.GetCredentialAsync());
    }

    [Fact]
    public async Task IsFingerprintEnabled_IsFalseWhenNoCredentialIsStored()
    {
        var vm = new AccountViewModel(new FakeTokenStore(), new FakeBiometricCredentialStore(), new FakeTenantApiClient());

        await vm.LoadFingerprintStateAsync();

        Assert.False(vm.IsFingerprintEnabled);
    }

    [Fact]
    public async Task IsFingerprintEnabled_IsTrueWhenACredentialIsStored()
    {
        var biometricStore = new FakeBiometricCredentialStore();
        await biometricStore.SaveCredentialAsync("ana", "hunter2");
        var vm = new AccountViewModel(new FakeTokenStore(), biometricStore, new FakeTenantApiClient());

        await vm.LoadFingerprintStateAsync();

        Assert.True(vm.IsFingerprintEnabled);
    }

    [Fact]
    public async Task EnableFingerprintSignInAsync_SavesTheCredentialAndUpdatesState()
    {
        var biometricStore = new FakeBiometricCredentialStore();
        var vm = new AccountViewModel(new FakeTokenStore(), biometricStore, new FakeTenantApiClient());

        var success = await vm.EnableFingerprintSignInAsync("ana", "hunter2");

        Assert.True(success);
        Assert.True(vm.IsFingerprintEnabled);
        Assert.Equal(("ana", "hunter2"), await biometricStore.GetCredentialAsync());
    }

    // FR-009: disabling fingerprint sign-in is independent of logging out - the session token
    // (if any) must be left untouched.
    [Fact]
    public async Task DisableFingerprintSignInAsync_ClearsOnlyTheCredentialNotTheSessionToken()
    {
        var tokenStore = new FakeTokenStore();
        await tokenStore.SaveTokenAsync("fake-jwt");
        var biometricStore = new FakeBiometricCredentialStore();
        await biometricStore.SaveCredentialAsync("ana", "hunter2");
        var vm = new AccountViewModel(tokenStore, biometricStore, new FakeTenantApiClient());
        await vm.LoadFingerprintStateAsync();

        await vm.DisableFingerprintSignInAsync();

        Assert.False(vm.IsFingerprintEnabled);
        Assert.Null(await biometricStore.GetCredentialAsync());
        Assert.Equal("fake-jwt", await tokenStore.GetTokenAsync());
    }

    // 034-ui-flow-polish US2 (FR-016/FR-017): Cuenta shows who is signed in.
    private static string MakeToken(string role, string username)
    {
        var json = $$"""{"sub":"7","http://schemas.microsoft.com/ws/2008/06/identity/claims/role":"{{role}}","http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name":"{{username}}"}""";
        var payload = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"header.{payload}.signature";
    }

    [Fact]
    public async Task LoadIdentityAsync_ForATenant_UsesThePerfil()
    {
        var tokenStore = new FakeTokenStore();
        await tokenStore.SaveTokenAsync(MakeToken("ApartmentOwner", TenantName));
        var api = new FakeTenantApiClient { Perfil = new() { ApartmentNumber = "502", OwnerName = "Laura Gómez" } };
        var vm = new AccountViewModel(tokenStore, new FakeBiometricCredentialStore(), api);

        await vm.LoadIdentityAsync();

        Assert.Equal(1, api.GetPerfilCallCount);
        Assert.Equal("Apto 502 · Laura Gómez", vm.PrimaryLine);
        Assert.Equal("Propietario", vm.RoleLabel);
        Assert.Equal($"Propietario · {TenantName}", vm.SecondaryLine);
        Assert.Equal("LG", vm.Initials);
    }

    [Fact]
    public async Task LoadIdentityAsync_WhenPerfilFails_FallsBackToUsernameWithoutError()
    {
        var tokenStore = new FakeTokenStore();
        await tokenStore.SaveTokenAsync(MakeToken("ApartmentOwner", TenantName));
        var api = new FakeTenantApiClient { ThrowOnPerfil = true };
        var vm = new AccountViewModel(tokenStore, new FakeBiometricCredentialStore(), api);

        await vm.LoadIdentityAsync();

        Assert.Equal(TenantName, vm.PrimaryLine);
        Assert.Equal("Propietario", vm.RoleLabel);
    }

    [Fact]
    public async Task LoadIdentityAsync_ForAnAdmin_NeverCallsPerfil()
    {
        var tokenStore = new FakeTokenStore();
        await tokenStore.SaveTokenAsync(MakeToken("Admin", AdminName));
        var api = new FakeTenantApiClient();
        var vm = new AccountViewModel(tokenStore, new FakeBiometricCredentialStore(), api);

        await vm.LoadIdentityAsync();

        Assert.Equal(0, api.GetPerfilCallCount);
        Assert.Equal(AdminName, vm.PrimaryLine);
        Assert.Equal("Administración", vm.RoleLabel);
        Assert.Equal("Administración", vm.SecondaryLine);
        Assert.Equal("AD", vm.Initials);
    }

    [Fact]
    public async Task LoadIdentityAsync_WithNoToken_LeavesEmptyLines()
    {
        var api = new FakeTenantApiClient();
        var vm = new AccountViewModel(new FakeTokenStore(), new FakeBiometricCredentialStore(), api);

        await vm.LoadIdentityAsync();

        Assert.Equal(0, api.GetPerfilCallCount);
        Assert.Equal(string.Empty, vm.PrimaryLine);
        Assert.Equal(string.Empty, vm.RoleLabel);
    }
}
