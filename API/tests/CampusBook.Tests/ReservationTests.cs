using System.ComponentModel.DataAnnotations;
using CampusBook.Api.Data;
using CampusBook.Api.Infrastructure;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Reservations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Tests;

public class ReservationTests
{
    [Fact]
    public void Reservation_CanBeCreated()
    {
        var r = new Reservation();
        Assert.NotNull(r);
    }

    [Fact]
    public void Mailer_Sends()
    {
        var mailer = new FakeMailer();
        mailer.Send("lotte.peeters@student.campusbook.local", "Test", "Hello");
        Assert.True(mailer.Sent);
    }

    [Fact]
    public void Repository_GetRequiredEntitiesThrowsWhenMissing()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<CampusDbContext>().UseSqlite(connection).Options;
        using var db = new CampusDbContext(options);
        db.Database.EnsureCreated();

        var repository = new ReservationRepository(db);

        Assert.Equal(
            "Reservation 42 not found",
            Assert.Throws<KeyNotFoundException>(() => repository.GetById(42)).Message);
        Assert.Equal(
            "User 42 not found",
            Assert.Throws<KeyNotFoundException>(() => repository.GetUser(42)).Message);
        Assert.Equal(
            "Resource 42 not found",
            Assert.Throws<KeyNotFoundException>(() => repository.GetResource(42)).Message);
        Assert.Null(repository.FindResource(42));
    }

    [Fact]
    public void CreateReservationRequest_RejectsMissingIds()
    {
        var request = new CreateReservationRequest
        {
            Start = DateTime.Now.AddHours(1),
            End = DateTime.Now.AddHours(2)
        };
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            results,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(results, result => result.ErrorMessage == "UserId is required");
        Assert.Contains(results, result => result.ErrorMessage == "ResourceId is required");
    }

    [Fact]
    public void CreateReservationRequest_RejectsEndBeforeStart()
    {
        var start = DateTime.Now.AddHours(1);
        var request = new CreateReservationRequest
        {
            UserId = 1,
            ResourceId = 1,
            Start = start,
            End = start
        };

        var exception = Assert.Throws<ArgumentException>(request.Validate);

        Assert.Equal("End must be after start", exception.Message);
    }

    [Fact]
    public void CreateReservationRequest_RejectsPastStart()
    {
        var request = new CreateReservationRequest
        {
            UserId = 1,
            ResourceId = 1,
            Start = DateTime.Now.AddMinutes(-6),
            End = DateTime.Now.AddHours(1)
        };

        var exception = Assert.Throws<ArgumentException>(request.Validate);

        Assert.Equal("Start is in the past", exception.Message);
    }

    [Fact]
    public void CreateReservationRequest_RejectsReservationLongerThanConfiguredLimit()
    {
        var start = DateTime.Now.AddHours(1);
        var request = new CreateReservationRequest
        {
            UserId = 1,
            ResourceId = 1,
            Start = start,
            End = start.AddHours(AppConfig.Instance.MaxHours + 1)
        };

        var exception = Assert.Throws<ArgumentException>(request.Validate);

        Assert.Equal(
            "Reservation too long, max " + AppConfig.Instance.MaxHours + " hours",
            exception.Message);
    }

    [Fact]
    public void Cancel_PendingReservation_SetsStatus()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<CampusDbContext>().UseSqlite(connection).Options;
        using var db = new CampusDbContext(options);
        db.Database.EnsureCreated();

        var reservation = new Reservation
        {
            UserId = 1,
            ResourceId = 3,
            Start = new DateTime(2030, 1, 8, 10, 0, 0),
            End = new DateTime(2030, 1, 8, 12, 0, 0),
            Status = ReservationStatus.Pending,
            Price = 8m,
            CreatedAt = DateTime.Now
        };
        db.Reservations.Add(reservation);
        db.SaveChanges();

        var repository = new ReservationRepository(db);
        var calculator = TestPricing.CreateCalculator();
        var service = new ReservationService(
            repository,
            calculator,
            new ReservationValidator(repository),
            new ReservationPricingService(calculator),
            new ReservationNotificationService(),
            new ReservationPaymentService());
        service.Cancel(reservation.Id);

        Assert.Equal(ReservationStatus.Cancelled, db.Reservations.Find(reservation.Id).Status);
    }

    private class FakeMailer : SmtpMailer
    {
        public bool Sent;

        public FakeMailer() : base("localhost")
        {
        }

        public override void Send(string to, string subject, string body)
        {
            Sent = true;
        }
    }
}
