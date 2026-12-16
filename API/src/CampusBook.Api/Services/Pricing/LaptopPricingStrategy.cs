using CampusBook.Api.Models;

namespace CampusBook.Api.Services.Pricing;

public class LaptopPricingStrategy : IResourcePricingStrategy
{
    private const decimal DayRateFromHours = 24m;

    public ResourceTypes Type => ResourceTypes.Laptop;

    public decimal StudentPrice(Resource resource, decimal hours, decimal days)
    {
        var price = hours * resource.HourlyRate;

        return hours > DayRateFromHours
            ? Math.Min(price, days * resource.DayRate)
            : price;
    }

    public decimal AssociationPrice(Resource resource, DateTime start, decimal hours, decimal days)
    {
        return days * resource.DayRate;
    }
}
