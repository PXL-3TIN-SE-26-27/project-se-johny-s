using CampusBook.Api.Models;

namespace CampusBook.Api.Services.Pricing;

public interface IResourcePricingStrategy
{
    ResourceTypes Type { get; }

    decimal StudentPrice(Resource resource, decimal hours, decimal days);

    decimal AssociationPrice(Resource resource, DateTime start, decimal hours, decimal days);

    decimal AlumnusPrice(Resource resource, decimal hours, decimal days)
    {
        return StudentPrice(resource, hours, days) * 1.5m;
    }
}
