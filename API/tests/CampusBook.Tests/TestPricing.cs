using CampusBook.Api.Options;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Pricing;
using Microsoft.Extensions.Options;

namespace CampusBook.Tests;

internal static class TestPricing
{
    /// <summary>Calculator with all strategies; uses the default <see cref="PricingOptions"/> (no campaign) unless given.</summary>
    public static PriceCalculator CreateCalculator(PricingOptions options = null)
    {
        return new PriceCalculator(
            new IResourcePricingStrategy[]
            {
                new RoomPricingStrategy(),
                new LaptopPricingStrategy(),
                new CameraPricingStrategy(),
                new PrinterPricingStrategy()
            },
            Options.Create(options ?? new PricingOptions()));
    }
}
