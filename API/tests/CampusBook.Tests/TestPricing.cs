using CampusBook.Api.Services;
using CampusBook.Api.Services.Pricing;

namespace CampusBook.Tests;

internal static class TestPricing
{
    public static PriceCalculator CreateCalculator()
    {
        return new PriceCalculator(new IResourcePricingStrategy[]
        {
            new RoomPricingStrategy(),
            new LaptopPricingStrategy(),
            new CameraPricingStrategy(),
            new PrinterPricingStrategy()
        });
    }
}
