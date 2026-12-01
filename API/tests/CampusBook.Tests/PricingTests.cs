using CampusBook.Api.Infrastructure;
using CampusBook.Api.Models;
using CampusBook.Api.Services;

namespace CampusBook.Tests;

public class PricingTests
{
    private static readonly object ConfigLock = new();

    private static User Student()
    {
        return new User { Id = 1, Name = "Test Student", Email = "test@student.campusbook.local", UserRole = UserRole.Student};
    }

    private static Resource Laptop()
    {
        return new Resource { Id = 3, Name = "Laptop L-01", Type = ResourceTypes.Laptop, HourlyRate = 4m, DayRate = 25m };
    }

    [Fact]
    public void Price_Student_Laptop_TwoHours()
    {
        lock (ConfigLock)
        {
            ResetCampaignConfig();

            var calc = new PriceCalculator();
            var start = new DateTime(2030, 1, 8, 10, 0, 0);

            var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

            Assert.Equal(8.00m, price);
        }
    }

    [Fact]
    public void WeekendSurcharge_Applied()
    {
        lock (ConfigLock)
        {
            ResetCampaignConfig();

            var calc = new PriceCalculator();
            var start = new DateTime(2030, 1, 12, 10, 0, 0); // Saturday

            var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

            Assert.Equal(10.00m, price);
        }
    }

    [Fact]
    public void CampaignDiscount_Applied()
    {
        lock (ConfigLock)
        {
            var config = AppConfig.Instance;
            var originalDiscount = config.CurrentCampaignDiscount;
            var originalEnd = config.CampaignEndsAt;

            try
            {
                config.CurrentCampaignDiscount = 0.10m;
                config.CampaignEndsAt = DateTime.Now.AddDays(1);
                var calc = new PriceCalculator();
                var start = new DateTime(2030, 1, 8, 10, 0, 0);

                var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

                Assert.Equal(7.20m, price);
            }
            finally
            {
                config.CurrentCampaignDiscount = originalDiscount;
                config.CampaignEndsAt = originalEnd;
            }
        }
    }

    private static void ResetCampaignConfig()
    {
        AppConfig.Instance.CurrentCampaignDiscount = 0m;
        AppConfig.Instance.CampaignEndsAt = DateTime.MinValue;
    }
}
