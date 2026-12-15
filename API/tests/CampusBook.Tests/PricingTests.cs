using CampusBook.Api.Models;
using CampusBook.Api.Options;

namespace CampusBook.Tests;

public class PricingTests
{
    // Runs until 2030-01-01; the default test clock (2029-12-01) is inside the campaign.
    private static readonly PricingOptions CampaignOf10Percent = new()
    {
        CampaignDiscount = 0.10m,
        CampaignEndsAt = new DateTime(2030, 1, 1)
    };

    private static User Student()
    {
        return new User { Id = 1, Name = "Test Student", Email = "test@student.campusbook.local", UserRole = UserRole.Student };
    }

    private static User Alumnus()
    {
        return new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus };
    }

    private static Resource Laptop()
    {
        return new Resource { Id = 3, Name = "Laptop L-01", Type = ResourceTypes.Laptop, HourlyRate = 4m, DayRate = 25m };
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
        return TestPricing.CreateCalculator().Calculate(resource, Alumnus(), start, end, insurance, false, false, false, false);
    }

    [Fact]
    public void Price_Student_Laptop_TwoHours()
    {
        var calc = TestPricing.CreateCalculator();
        var start = new DateTime(2030, 1, 8, 10, 0, 0);

        var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

        Assert.Equal(8.00m, price);
    }

    [Fact]
    public void WeekendSurcharge_Applied()
    {
        var calc = TestPricing.CreateCalculator();
        var start = new DateTime(2030, 1, 12, 10, 0, 0); // Saturday

        var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

        Assert.Equal(10.00m, price);
    }

    [Fact]
    public void WeekendSurcharge_ComesFromOptions()
    {
        var calc = TestPricing.CreateCalculator(new PricingOptions { WeekendSurcharge = 0.50m });
        var start = new DateTime(2030, 1, 12, 10, 0, 0); // Saturday

        var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

        Assert.Equal(12.00m, price);
    }

    [Fact]
    public void CampaignDiscount_Applied()
    {
        var calc = TestPricing.CreateCalculator(CampaignOf10Percent);
        var start = new DateTime(2030, 1, 8, 10, 0, 0);

        var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

        Assert.Equal(7.20m, price);
    }

    [Fact]
    public void CampaignDiscount_NotApplied_AfterCampaignEnded()
    {
        var dayAfterCampaign = TestClock.At(new DateTime(2030, 1, 2, 9, 0, 0));
        var calc = TestPricing.CreateCalculator(CampaignOf10Percent, dayAfterCampaign);
        var start = new DateTime(2030, 1, 8, 10, 0, 0);

        var price = calc.Calculate(Laptop(), Student(), start, start.AddHours(2), false, false, false, false, false);

        Assert.Equal(8.00m, price);
    }

    [Fact]
    public void CancellationFee_ConfirmedWithin24Hours_IsHalfThePrice()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        var calc = TestPricing.CreateCalculator(timeProvider: TestClock.At(start.AddHours(-23)));
        var reservation = new Reservation { Start = start, Status = ReservationStatus.Confirmed, Price = 30m };

        Assert.Equal(15.00m, calc.CancellationFee(reservation));
    }

    [Fact]
    public void CancellationFee_ConfirmedMoreThan24HoursAhead_IsFree()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        var calc = TestPricing.CreateCalculator(timeProvider: TestClock.At(start.AddHours(-25)));
        var reservation = new Reservation { Start = start, Status = ReservationStatus.Confirmed, Price = 30m };

        Assert.Equal(0m, calc.CancellationFee(reservation));
    }

    [Fact]
    public void Alumnus_Example1_Laptop_TwoHours()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        Assert.Equal(12.00m, AlumnusPrice(Laptop(), start, start.AddHours(2)));
    }

    [Fact]
    public void Alumnus_Example2_Laptop_TuesdayToWednesday_DayCap()
    {
        var start = new DateTime(2030, 1, 8, 8, 0, 0);
        var end = new DateTime(2030, 1, 9, 14, 0, 0);
        Assert.Equal(75.00m, AlumnusPrice(Laptop(), start, end));
    }

    [Fact]
    public void Alumnus_Example3_Camera_SixHours()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        Assert.Equal(81.00m, AlumnusPrice(Camera(), start, start.AddHours(6)));
    }

    [Fact]
    public void Alumnus_Example4_Printer_TwoHours_IncludesStartupCost()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        Assert.Equal(21.75m, AlumnusPrice(Printer(), start, start.AddHours(2)));
    }

    [Fact]
    public void Alumnus_Example5_Room_SixHours()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        Assert.Equal(108.00m, AlumnusPrice(Room(), start, start.AddHours(6)));
    }

    [Fact]
    public void Alumnus_Example6_Laptop_Saturday_WeekendSurcharge()
    {
        var start = new DateTime(2030, 1, 12, 10, 0, 0); // Saturday
        Assert.Equal(15.00m, AlumnusPrice(Laptop(), start, start.AddHours(2)));
    }

    [Fact]
    public void Alumnus_Example7_Laptop_WithInsurance()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        Assert.Equal(13.20m, AlumnusPrice(Laptop(), start, start.AddHours(2), insurance: true));
    }

    [Fact]
    public void Alumnus_Example8_Laptop_Campaign10Percent()
    {
        var start = new DateTime(2030, 1, 8, 10, 0, 0);

        var price = TestPricing.CreateCalculator(CampaignOf10Percent)
            .Calculate(Laptop(), Alumnus(), start, start.AddHours(2), false, false, false, false, false);

        Assert.Equal(10.80m, price);
    }
}
