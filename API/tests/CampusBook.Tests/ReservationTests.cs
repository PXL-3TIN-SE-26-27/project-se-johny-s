using CampusBook.Api.Data;
using CampusBook.Api.Infrastructure;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Services;
using Moq;

namespace CampusBook.Tests;

public class ReservationTests
{
    private static readonly DateTime Tuesday10h = new(2030, 1, 8, 10, 0, 0);

    private static Mock<IReservationRepository> RepoWith(User user, Resource resource, List<Reservation> existing = null)
    {
        var repo = new Mock<IReservationRepository>();
        repo.Setup(r => r.GetUser(user.Id)).Returns(user);
        repo.Setup(r => r.GetResource(resource.Id)).Returns(resource);
        repo.Setup(r => r.HasOverlap(resource.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(false);
        repo.Setup(r => r.GetByUser(user.Id)).Returns(existing ?? new List<Reservation>());
        return repo;
    }

    private static ReservationService CreateService(Mock<IReservationRepository> repo)
    {
        return new ReservationService(repo.Object, TestPricing.CreateCalculator());
    }

    private static CreateReservationRequest Request(User user, Resource resource, int hours)
    {
        return new CreateReservationRequest
        {
            UserId = user.Id,
            ResourceId = resource.Id,
            Start = Tuesday10h,
            End = Tuesday10h.AddHours(hours)
        };
    }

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
        var reservation = new Reservation
        {
            Id = 1,
            UserId = 1,
            ResourceId = 3,
            Start = Tuesday10h,
            End = Tuesday10h.AddHours(2),
            Status = ReservationStatus.Pending,
            Price = 8m,
            CreatedAt = DateTime.Now
        };
        var repo = new Mock<IReservationRepository>();
        repo.Setup(r => r.GetById(reservation.Id)).Returns(reservation);
        repo.Setup(r => r.GetUser(1)).Returns(new User { Id = 1, Name = "Lotte Peeters", Email = "lotte.peeters@student.campusbook.local", UserRole = UserRole.Student });

        CreateService(repo).Cancel(reservation.Id);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        repo.Verify(r => r.Update(reservation), Times.Once);
        repo.Verify(r => r.SaveChanges(), Times.Once);
    }

    [Fact]
    public void Alumnus_Example3_Camera_NoDeposit()
    {
        var elif = new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus };
        var camera = new Resource { Id = 6, Name = "Canon R6 kit", Type = ResourceTypes.Camera, Location = "Mediatheek", HourlyRate = 9m, DayRate = 55m };
        var repo = RepoWith(elif, camera);

        var dto = CreateService(repo).Create(Request(elif, camera, hours: 6));

        Assert.Equal(0.00m, dto.Deposit);
        repo.Verify(r => r.Add(It.Is<Reservation>(res => res.Deposit == 0m)), Times.Once);
    }

    [Fact]
    public void Alumnus_Example5_Room_LongerThanFourHours_IsAllowed()
    {
        var elif = new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus };
        var room = new Resource { Id = 1, Name = "Lokaal B.204", Type = ResourceTypes.Room, Location = "Blok B", HourlyRate = 12m, DayRate = 80m };
        var repo = RepoWith(elif, room);

        var dto = CreateService(repo).Create(Request(elif, room, hours: 6));

        Assert.Equal(ReservationStatus.Pending, dto.Status);
        repo.Verify(r => r.Add(It.IsAny<Reservation>()), Times.Once);
    }

    [Fact]
    public void Alumnus_HasNoMaximumOfOpenReservations()
    {
        var open = new List<Reservation>
        {
            new() { UserId = 8, Status = ReservationStatus.Pending },
            new() { UserId = 8, Status = ReservationStatus.Confirmed },
            new() { UserId = 8, Status = ReservationStatus.CheckedOut }
        };
        var elif = new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus };
        var laptop = new Resource { Id = 3, Name = "Laptop L-01", Type = ResourceTypes.Laptop, Location = "Uitleenbalie", HourlyRate = 4m, DayRate = 25m };
        var repo = RepoWith(elif, laptop, open);

        var dto = CreateService(repo).Create(Request(elif, laptop, hours: 2));

        Assert.Equal(ReservationStatus.Pending, dto.Status);
        repo.Verify(r => r.Add(It.IsAny<Reservation>()), Times.Once);
    }

    [Fact]
    public void Alumnus_CanConfirm_WithoutPaying()
    {
        var reservation = new Reservation
        {
            Id = 1,
            UserId = 8,
            ResourceId = 3,
            Start = Tuesday10h,
            End = Tuesday10h.AddHours(2),
            Status = ReservationStatus.Pending,
            Price = 12m,
            Paid = false
        };
        var repo = new Mock<IReservationRepository>();
        repo.Setup(r => r.GetById(reservation.Id)).Returns(reservation);
        repo.Setup(r => r.GetUser(8)).Returns(new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus });

        var confirmed = CreateService(repo).Confirm(reservation.Id);

        Assert.Equal(ReservationStatus.Confirmed, confirmed.Status);
        Assert.False(confirmed.Paid);
        repo.Verify(r => r.SaveChanges(), Times.Once);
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
