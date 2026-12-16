using CampusBook.Api.Options;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Pricing;
using Microsoft.Extensions.Options;

namespace CampusBook.Tests;

internal static class TestPricing
{
    /// <summary>
    /// Calculator with all strategies. Uses the default <see cref="PricingOptions"/> (no campaign)
    /// and a clock at <see cref="TestClock.DefaultNow"/> unless given.
    /// </summary>
    public static PriceCalculator CreateCalculator(PricingOptions options = null, TimeProvider timeProvider = null)
    {
        return new PriceCalculator(
            new IResourcePricingStrategy[]
            {
                new RoomPricingStrategy(),
                new LaptopPricingStrategy(),
                new CameraPricingStrategy(),
                new PrinterPricingStrategy()
            },
            Options.Create(options ?? new PricingOptions()),
            timeProvider ?? TestClock.At(TestClock.DefaultNow));
    }
}
