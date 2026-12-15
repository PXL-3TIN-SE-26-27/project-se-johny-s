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

    private static User Alumnus()
        {
            return new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus };
        }

        private static Resource Camera()
        {
            return new Resource { Id = 6, Name = "Canon R6 kit", Type = ResourceTypes.Camera, HourlyRate = 9m, DayRate = 55m };
        }

        private static Resource Printer()
        {
            return new Resource { Id = 8, Name = "Prusa MK4", Type = ResourceTypes.Printer, HourlyRate = 6m, DayRate = 40m };
        }

        private static Resource Room()
        {
            return new Resource { Id = 1, Name = "Lokaal B.204", Type = ResourceTypes.Room, HourlyRate = 12m, DayRate = 80m };
        }

        private static decimal AlumnusPrice(Resource resource, DateTime start, DateTime end, bool insurance = false)
        {
            ResetCampaignConfig();
            return TestPricing.CreateCalculator().Calculate(resource, Alumnus(), start, end, insurance, false, false, false, false);
        }

        [Fact]
        public void Alumnus_Example1_Laptop_TwoHours()
        {
            lock (ConfigLock)
            {
                var start = new DateTime(2030, 1, 8, 10, 0, 0);
                Assert.Equal(12.00m, AlumnusPrice(Laptop(), start, start.AddHours(2)));
            }
        }

        [Fact]
        public void Alumnus_Example2_Laptop_TuesdayToWednesday_DayCap()
        {
            lock (ConfigLock)
            {
                var start = new DateTime(2030, 1, 8, 8, 0, 0);
                var end = new DateTime(2030, 1, 9, 14, 0, 0);
                Assert.Equal(75.00m, AlumnusPrice(Laptop(), start, end));
            }
        }

        [Fact]
        public void Alumnus_Example3_Camera_SixHours()
        {
            lock (ConfigLock)
            {
                var start = new DateTime(2030, 1, 8, 10, 0, 0);
                Assert.Equal(81.00m, AlumnusPrice(Camera(), start, start.AddHours(6)));
            }
        }

        [Fact]
        public void Alumnus_Example4_Printer_TwoHours_IncludesStartupCost()
        {
            lock (ConfigLock)
            {
                var start = new DateTime(2030, 1, 8, 10, 0, 0);
                Assert.Equal(21.75m, AlumnusPrice(Printer(), start, start.AddHours(2)));
            }
        }

        [Fact]
        public void Alumnus_Example5_Room_SixHours()
        {
            lock (ConfigLock)
            {
                var start = new DateTime(2030, 1, 8, 10, 0, 0);
                Assert.Equal(108.00m, AlumnusPrice(Room(), start, start.AddHours(6)));
            }
        }

        [Fact]
        public void Alumnus_Example6_Laptop_Saturday_WeekendSurcharge()
        {
            lock (ConfigLock)
            {
                var start = new DateTime(2030, 1, 12, 10, 0, 0); // Saturday
                Assert.Equal(15.00m, AlumnusPrice(Laptop(), start, start.AddHours(2)));
            }
        }

        [Fact]
        public void Alumnus_Example7_Laptop_WithInsurance()
        {
            lock (ConfigLock)
            {
                var start = new DateTime(2030, 1, 8, 10, 0, 0);
                Assert.Equal(13.20m, AlumnusPrice(Laptop(), start, start.AddHours(2), insurance: true));
            }
        }

        [Fact]
        public void Alumnus_Example8_Laptop_Campaign10Percent()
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
                    var start = new DateTime(2030, 1, 8, 10, 0, 0);

                    var price = TestPricing.CreateCalculator().Calculate(Laptop(), Alumnus(), start, start.AddHours(2), false, false, false, false, false);

                    Assert.Equal(10.80m, price);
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
