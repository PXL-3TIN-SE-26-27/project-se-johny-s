using CampusBook.Api.Models;

namespace CampusBook.Api.Services.Pricing;

public class PrinterPricingStrategy : IResourcePricingStrategy
{
    private const decimal SetupFee = 2.50m;

    public ResourceTypes Type => ResourceTypes.Printer;

    public decimal StudentPrice(Resource resource, decimal hours, decimal days)
    {
        return hours * resource.HourlyRate + SetupFee;
    }

    public decimal AssociationPrice(Resource resource, DateTime start, decimal hours, decimal days)
    {
        return hours * resource.HourlyRate + SetupFee;
    }
}
