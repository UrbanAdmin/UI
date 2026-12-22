using UrbanAdmin.Tenant.Mobile.Core.ViewModels;

namespace UrbanAdmin.Tenant.Mobile.Tests.ViewModels;

// 034-ui-flow-polish T055 (FR-009): a metered tenant Pagos row opens Lecturas for the same service and month; other rows open nothing.
public class ConceptLinkTests
{
    [Theory]
    [InlineData("Agua")]
    [InlineData("Luz")]
    [InlineData("Gas")]
    public void MeteredServices_LinkToLecturasForThatMonth(string utility)
    {
        var link = ConceptLink.For(utility, 11, 2026);

        Assert.NotNull(link);
        Assert.Equal($"LecturasDetalle?service={utility}&month=11&year=2026", link.Route);
        Assert.Equal($"Ver la lectura de {utility} de noviembre", link.Description);
    }

    [Theory]
    [InlineData("Arriendo")]
    [InlineData("Administración")]
    [InlineData("Parqueadero")]
    [InlineData("")]
    public void OtherConcepts_HaveNoLink(string utility) => Assert.Null(ConceptLink.For(utility, 11, 2026));

    [Fact]
    public void MatchingIgnoresCase_AndTheRouteUsesTheServiceName()
    {
        var link = ConceptLink.For("gas", 3, 2026);

        Assert.Equal("LecturasDetalle?service=Gas&month=3&year=2026", link?.Route);
    }
}
