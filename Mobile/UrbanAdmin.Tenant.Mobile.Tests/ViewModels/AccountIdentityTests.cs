using UrbanAdmin.Tenant.Mobile.Core.Models;
using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish US2 (FR-016/FR-017): the two lines the Cuenta identity card shows.
public class AccountIdentityTests
{
    [Fact]
    public void Owner_WithPerfil_ShowsApartmentAndName()
    {
        var (primary, role) = AccountIdentity.Build(
            "ApartmentOwner", "owner502", new PerfilModel { ApartmentNumber = " 502 ", OwnerName = " Laura Gómez " });

        Assert.Equal("Apto 502 · Laura Gómez", primary);
        Assert.Equal("Propietario", role);
    }

    [Fact]
    public void Owner_WithOnlyOnePerfilPart_ShowsThatPart()
    {
        Assert.Equal("Apto 502", AccountIdentity.Build("ApartmentOwner", "owner502", new PerfilModel { ApartmentNumber = "502" }).PrimaryLine);
        Assert.Equal("Laura Gómez", AccountIdentity.Build("ApartmentOwner", "owner502", new PerfilModel { OwnerName = "Laura Gómez" }).PrimaryLine);
    }

    [Fact]
    public void Owner_WithoutPerfil_FallsBackToUsername()
    {
        var (primary, role) = AccountIdentity.Build("ApartmentOwner", "owner502", null);

        Assert.Equal("owner502", primary);
        Assert.Equal("Propietario", role);
    }

    [Fact]
    public void Owner_WithEmptyPerfil_FallsBackToUsername()
    {
        Assert.Equal("owner502", AccountIdentity.Build("ApartmentOwner", "owner502", new PerfilModel()).PrimaryLine);
    }

    [Fact]
    public void Admin_ShowsUsernameAndAdministracion()
    {
        var (primary, role) = AccountIdentity.Build("Admin", "admin", null);

        Assert.Equal("admin", primary);
        Assert.Equal("Administración", role);
    }

    [Fact]
    public void Admin_IgnoresAnyPerfil()
    {
        Assert.Equal("admin", AccountIdentity.Build("Admin", "admin", new PerfilModel { ApartmentNumber = "502" }).PrimaryLine);
    }

    // Mockup: "Propietario · laura.gomez" under the apartment line; never the username twice.
    [Fact]
    public void SecondaryLine_AddsUsernameOnlyWhenThePrimaryLineIsNotIt()
    {
        Assert.Equal("Propietario · owner502", AccountIdentity.SecondaryLine("Propietario", "owner502", "Apto 502 · Laura Gómez"));
        Assert.Equal("Propietario", AccountIdentity.SecondaryLine("Propietario", "owner502", "owner502"));
        Assert.Equal("Administración", AccountIdentity.SecondaryLine("Administración", "admin", "admin"));
        Assert.Equal("Propietario", AccountIdentity.SecondaryLine("Propietario", null, "Apto 502"));
        Assert.Equal("owner502", AccountIdentity.SecondaryLine("", "owner502", "Apto 502"));
    }

    [Theory]
    [InlineData("Laura Gómez", "LG")]
    [InlineData("  laura   gómez  ruiz ", "LG")]
    [InlineData("admin", "AD")]
    [InlineData("a", "A")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Initials_TakeTwoLetters(string? name, string expected)
    {
        Assert.Equal(expected, AccountIdentity.Initials(name));
    }

    [Fact]
    public void MissingRoleAndUsername_NeverThrow()
    {
        var (primary, role) = AccountIdentity.Build(null, null, null);

        Assert.Equal(string.Empty, primary);
        Assert.Equal(string.Empty, role);
    }
}
