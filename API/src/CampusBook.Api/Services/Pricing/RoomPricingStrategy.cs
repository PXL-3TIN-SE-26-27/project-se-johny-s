using CampusBook.Api.Models;

namespace CampusBook.Api.Services.Pricing;

public class RoomPricingStrategy : IResourcePricingStrategy
{
    private const decimal AssociationWeekdayFactor = 0.8m;

    public ResourceTypes Type => ResourceTypes.Room;

    public decimal StudentPrice(Resource resource, decimal hours, decimal days)
    {
        return hours * resource.HourlyRate;
    }

    public decimal AssociationPrice(Resource resource, DateTime start, decimal hours, decimal days)
    {
        var price = days * resource.DayRate;

        var isWeekday = start.DayOfWeek is not DayOfWeek.Saturday
            and not DayOfWeek.Sunday;

        return isWeekday ? price * AssociationWeekdayFactor : price;
    }
}
