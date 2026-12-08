using CampusBook.Api.Data;
using CampusBook.Api.Infrastructure;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Services;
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

        var service = new ReservationService(new ReservationRepository(db), new PriceCalculator());
        service.Cancel(reservation.Id);

        Assert.Equal(ReservationStatus.Cancelled, db.Reservations.Find(reservation.Id).Status);
    }

    // Alumnus (issue #17): Elif Yilmaz is gebruiker 8 in de seed data.

    private static ReservationService CreateService(CampusDbContext db)
    {
        return new ReservationService(new ReservationRepository(db), new PriceCalculator());
    }

    private static CampusDbContext CreateDb(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<CampusDbContext>().UseSqlite(connection).Options;
        var db = new CampusDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public void Alumnus_Example3_Camera_NoDeposit()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);

        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        var dto = CreateService(db).Create(new CreateReservationRequest
        {
            UserId = 8, ResourceId = 6, Start = start, End = start.AddHours(6)
        });

        Assert.Equal(0.00m, dto.Deposit);
    }

    [Fact]
    public void Alumnus_Example5_Room_LongerThanFourHours_IsAllowed()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);

        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        var dto = CreateService(db).Create(new CreateReservationRequest
        {
            UserId = 8, ResourceId = 1, Start = start, End = start.AddHours(6)
        });

        Assert.Equal(ReservationStatus.Pending, dto.Status);
    }

    [Fact]
    public void Alumnus_CanConfirm_WithoutPaying()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = CreateDb(connection);
        var service = CreateService(db);

        var start = new DateTime(2030, 1, 8, 10, 0, 0);
        var dto = service.Create(new CreateReservationRequest
        {
            UserId = 8, ResourceId = 3, Start = start, End = start.AddHours(2)
        });

        var confirmed = service.Confirm(dto.Id);

        Assert.Equal(ReservationStatus.Confirmed, confirmed.Status);
        Assert.False(confirmed.Paid);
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
