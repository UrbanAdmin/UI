using UrbanAdmin.Tenant.Mobile.Core.Formatting;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

public record ConceptLinkResult(string Route, string Description);

// 034-ui-flow-polish (FR-009): a metered tenant Pagos row (Agua, Luz, Gas) opens Lecturas for the same service and month,
// pushed with back (route LecturasDetalle); any other concept has no link and its row is not tappable.
public static class ConceptLink
{
    private static readonly string[] MeteredServices = ["Agua", "Luz", "Gas"];

    public static ConceptLinkResult? For(string? utility, int month, int year)
    {
        var service = MeteredServices.FirstOrDefault(s => string.Equals(s, utility?.Trim(), StringComparison.OrdinalIgnoreCase));
        return service is null
            ? null
            : new ConceptLinkResult(
                $"LecturasDetalle?service={service}&month={month}&year={year}",
                $"Ver la lectura de {service} de {CarteraFormatting.MonthName(month).ToLowerInvariant()}");
    }
}
