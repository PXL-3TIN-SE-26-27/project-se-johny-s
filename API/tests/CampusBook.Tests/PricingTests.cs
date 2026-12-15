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

            var calc = TestPricing.CreateCalculator();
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

            var calc = TestPricing.CreateCalculator();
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
                var calc = TestPricing.CreateCalculator();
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

    private static Resource ResourceOf(ResourceTypes type)
    {
        return type switch
        {
            ResourceTypes.Room => new Resource { Id = 1, Name = "Lokaal B.204", Type = type, HourlyRate = 12m, DayRate = 80m },
            ResourceTypes.Laptop => Laptop(),
            ResourceTypes.Camera => new Resource { Id = 6, Name = "Canon R6 kit", Type = type, HourlyRate = 9m, DayRate = 55m },
            ResourceTypes.Printer => new Resource { Id = 8, Name = "Prusa MK4", Type = type, HourlyRate = 6m, DayRate = 40m },
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }

    private static User UserWithRole(UserRole role)
    {
        return new User { Id = 99, Name = "Test", Email = "test@campusbook.local", UserRole = role };
    }

    [Theory]
    [InlineData(UserRole.Student, ResourceTypes.Laptop, 8, 2, 8.00)]
    [InlineData(UserRole.Student, ResourceTypes.Laptop, 8, 30, 50.00)]
    [InlineData(UserRole.Student, ResourceTypes.Camera, 8, 3, 27.00)]
    [InlineData(UserRole.Student, ResourceTypes.Camera, 8, 10, 55.00)]
    [InlineData(UserRole.Student, ResourceTypes.Printer, 8, 3, 20.50)]
    [InlineData(UserRole.Student, ResourceTypes.Room, 8, 3, 36.00)]
    [InlineData(UserRole.Association, ResourceTypes.Room, 8, 3, 64.00)]
    [InlineData(UserRole.Association, ResourceTypes.Room, 12, 3, 100.00)]
    [InlineData(UserRole.Association, ResourceTypes.Laptop, 8, 3, 25.00)]
    [InlineData(UserRole.Association, ResourceTypes.Camera, 8, 30, 110.00)]
    [InlineData(UserRole.Association, ResourceTypes.Printer, 8, 3, 20.50)]
    public void BasePrice_PerRoleAndResourceType(UserRole role, ResourceTypes type, int day, int hours, double expected)
    {
        lock (ConfigLock)
        {
            ResetCampaignConfig();

            var calc = TestPricing.CreateCalculator();
            var start = new DateTime(2030, 1, day, 10, 0, 0);

            var price = calc.Calculate(ResourceOf(type), UserWithRole(role), start, start.AddHours(hours), false, false, false, false, false);

            Assert.Equal((decimal)expected, price);
        }
    }

    [Fact]
    public void Staff_PaysNothing_EvenWithExtrasThatWouldOtherwiseFail()
    {
        lock (ConfigLock)
        {
            ResetCampaignConfig();

            var calc = TestPricing.CreateCalculator();
            var start = new DateTime(2030, 1, 8, 10, 0, 0);

            var price = calc.Calculate(ResourceOf(ResourceTypes.Room), UserWithRole(UserRole.Staff), start, start.AddHours(3), true, true, true, true, true);

            Assert.Equal(0m, price);
        }
    }

    [Fact]
    public void UnknownRole_Throws()
    {
        var calc = TestPricing.CreateCalculator();
        var start = new DateTime(2030, 1, 8, 10, 0, 0);

        Assert.Throws<InvalidOperationException>(() =>
            calc.Calculate(Laptop(), UserWithRole(UserRole.Admin), start, start.AddHours(2), false, false, false, false, false));
    }

    private static void ResetCampaignConfig()
    {
        AppConfig.Instance.CurrentCampaignDiscount = 0m;
        AppConfig.Instance.CampaignEndsAt = DateTime.MinValue;
    }
}
