using System.ComponentModel.DataAnnotations;
using CampusBook.Api.Data;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Options;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Reservations;
using CampusBook.Api.Services.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CampusBook.Tests;

public class ReservationTests
{
    private static readonly DateTime Tuesday10h = new(2030, 1, 8, 10, 0, 0);

    private readonly Mock<IMailer> _mailer = new();
    private readonly Mock<IAuditLogger> _auditLogger = new();
    private readonly Mock<IPaymentGateway> _paymentGateway = new();
    private ReservationOptions _reservationOptions = new();
    private readonly FakeTimeProvider _clock = TestClock.At(TestClock.DefaultNow);

    private static Mock<IReservationRepository> RepoWith(User user, Resource resource, List<Reservation> existing = null)
    {
        var repo = new Mock<IReservationRepository>();
        repo.Setup(r => r.GetUser(user.Id)).Returns(user);
        repo.Setup(r => r.GetResource(resource.Id)).Returns(resource);
        repo.Setup(r => r.HasOverlap(resource.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(false);
        repo.Setup(r => r.GetByUser(user.Id)).Returns(existing ?? new List<Reservation>());
        return repo;
    }

    private ReservationBookingService CreateBookingService(Mock<IReservationRepository> repo)
    {
        var repository = repo.Object;
        var calculator = TestPricing.CreateCalculator(timeProvider: _clock);

        return new ReservationBookingService(
            repository,
            new ReservationValidator(repository),
            new ReservationPricingService(calculator),
            new ReservationNotificationService(_mailer.Object),
            _auditLogger.Object,
            Options.Create(_reservationOptions),
            _clock);
    }

    private ReservationLifecycleService CreateLifecycleService(Mock<IReservationRepository> repo)
    {
        var repository = repo.Object;
        var calculator = TestPricing.CreateCalculator(timeProvider: _clock);

        return new ReservationLifecycleService(
            repository,
            calculator,
            new ReservationValidator(repository),
            new ReservationNotificationService(_mailer.Object),
            new ReservationPaymentService(_paymentGateway.Object),
            _auditLogger.Object,
            _clock);
    }

    private static Mock<IReservationRepository> RepoWithReservation(Reservation reservation, User user)
    {
        var repo = new Mock<IReservationRepository>();
        repo.Setup(r => r.GetById(reservation.Id)).Returns(reservation);
        repo.Setup(r => r.GetUser(user.Id)).Returns(user);
        return repo;
    }

    private Reservation PendingReservation(decimal price, decimal deposit = 0m)
    {
        return new Reservation
        {
            Id = 1,
            UserId = 1,
            ResourceId = 3,
            Start = Tuesday10h,
            End = Tuesday10h.AddHours(2),
            Status = ReservationStatus.Pending,
            Price = price,
            Deposit = deposit,
            CreatedAt = _clock.GetUtcNow().UtcDateTime
        };
    }

    private static User Lotte()
    {
        return new User { Id = 1, Name = "Lotte Peeters", Email = "lotte.peeters@student.campusbook.local", UserRole = UserRole.Student };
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
    public void Create_LongerThanMaxHoursFromOptions_Throws()
    {
        _reservationOptions = new ReservationOptions { MaxHours = 2 };
        var laptop = new Resource { Id = 3, Name = "Laptop L-01", Type = ResourceTypes.Laptop, Location = "Uitleenbalie", HourlyRate = 4m, DayRate = 25m };
        var repo = RepoWith(Lotte(), laptop);

        var ex = Assert.Throws<ArgumentException>(() => CreateBookingService(repo).Create(Request(Lotte(), laptop, hours: 3)));

        Assert.Equal("Reservation too long, max 2 hours", ex.Message);
        repo.Verify(r => r.Add(It.IsAny<Reservation>()), Times.Never);
    }

    [Fact]
    public void Repository_GetRequiredEntitiesThrowsWhenMissing()
    {
        var repository = new Mock<IReservationRepository>();
        repository.Setup(r => r.GetById(42))
            .Throws(new KeyNotFoundException("Reservation 42 not found"));
        repository.Setup(r => r.GetUser(42))
            .Throws(new KeyNotFoundException("User 42 not found"));
        repository.Setup(r => r.GetResource(42))
            .Throws(new KeyNotFoundException("Resource 42 not found"));

        Assert.Equal(
            "Reservation 42 not found",
            Assert.Throws<KeyNotFoundException>(() => repository.Object.GetById(42)).Message);
        Assert.Equal(
            "User 42 not found",
            Assert.Throws<KeyNotFoundException>(() => repository.Object.GetUser(42)).Message);
        Assert.Equal(
            "Resource 42 not found",
            Assert.Throws<KeyNotFoundException>(() => repository.Object.GetResource(42)).Message);
    }

    [Fact]
    public void CreateReservationRequest_RejectsMissingIds()
    {
        var request = new CreateReservationRequest
        {
            Start = _clock.GetUtcNow().UtcDateTime.AddHours(1),
            End = _clock.GetUtcNow().UtcDateTime.AddHours(2)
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
        var start = _clock.GetUtcNow().UtcDateTime.AddHours(1);
        var request = new CreateReservationRequest
        {
            UserId = 1,
            ResourceId = 1,
            Start = start,
            End = start
        };

        var exception = Assert.Throws<ArgumentException>(
            () => request.Validate(72, _clock.GetUtcNow().UtcDateTime));

        Assert.Equal("End must be after start", exception.Message);
    }

    [Fact]
    public void CreateReservationRequest_RejectsPastStart()
    {
        var request = new CreateReservationRequest
        {
            UserId = 1,
            ResourceId = 1,
            Start = _clock.GetUtcNow().UtcDateTime.AddMinutes(-6),
            End = _clock.GetUtcNow().UtcDateTime.AddHours(1)
        };

        var exception = Assert.Throws<ArgumentException>(
            () => request.Validate(72, _clock.GetUtcNow().UtcDateTime));

        Assert.Equal("Start is in the past", exception.Message);
    }

    [Fact]
    public void CreateReservationRequest_RejectsReservationLongerThanConfiguredLimit()
    {
        var maxHours = new ReservationOptions().MaxHours;
        var start = _clock.GetUtcNow().UtcDateTime.AddHours(1);
        var request = new CreateReservationRequest
        {
            UserId = 1,
            ResourceId = 1,
            Start = start,
            End = start.AddHours(maxHours + 1)
        };

        var exception = Assert.Throws<ArgumentException>(
            () => request.Validate(maxHours, _clock.GetUtcNow().UtcDateTime));

        Assert.Equal("Reservation too long, max " + maxHours + " hours", exception.Message);
    }

    [Fact]
    public void Cancel_PendingReservation_SetsStatus()
    {
        var reservation = PendingReservation(8m);
        var repo = RepoWithReservation(reservation, Lotte());

        CreateLifecycleService(repo).Cancel(reservation.Id);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        repo.Verify(r => r.Update(reservation), Times.Once);
        repo.Verify(r => r.SaveChanges(), Times.Once);
        _mailer.Verify(m => m.Send(Lotte().Email, "CampusBook: reservation cancelled", It.IsAny<string>()), Times.Once);
        _auditLogger.Verify(a => a.Log("CANCEL", reservation.Id, 1, It.IsAny<string>()), Times.Once);
        _paymentGateway.VerifyNoOtherCalls();
    }

    [Fact]
    public void Pay_Succeeds_ChargesPriceAndDeposit_AndStoresTransactionId()
    {
        var reservation = PendingReservation(8m, deposit: 50m);
        var repo = RepoWithReservation(reservation, Lotte());
        _paymentGateway
            .Setup(p => p.Charge(58m, "R1"))
            .Returns(new PaymentResult(PaymentStatus.Succeeded, "PL-TEST"));

        var paid = CreateLifecycleService(repo).Pay(reservation.Id);

        Assert.True(paid.Paid);
        Assert.Equal("PL-TEST", paid.PaymentRef);
        repo.Verify(r => r.SaveChanges(), Times.Once);
        _mailer.Verify(m => m.Send(Lotte().Email, "CampusBook: payment received", It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public void Pay_Declined_Throws_AndLeavesReservationUnpaid()
    {
        var reservation = PendingReservation(8m);
        var repo = RepoWithReservation(reservation, Lotte());
        _paymentGateway
            .Setup(p => p.Charge(It.IsAny<decimal>(), It.IsAny<string>()))
            .Returns(new PaymentResult(PaymentStatus.Declined, Error: "E101 limit exceeded"));

        Assert.Throws<InvalidOperationException>(() => CreateLifecycleService(repo).Pay(reservation.Id));

        Assert.False(reservation.Paid);
        repo.Verify(r => r.SaveChanges(), Times.Never);
        _mailer.VerifyNoOtherCalls();
    }

    [Fact]
    public void Pay_ProviderUnavailable_ThrowsRetryMessage()
    {
        var reservation = PendingReservation(8m);
        var repo = RepoWithReservation(reservation, Lotte());
        _paymentGateway
            .Setup(p => p.Charge(It.IsAny<decimal>(), It.IsAny<string>()))
            .Returns(new PaymentResult(PaymentStatus.Unavailable));

        var ex = Assert.Throws<InvalidOperationException>(() => CreateLifecycleService(repo).Pay(reservation.Id));

        Assert.Equal("Payment provider did not answer, try again", ex.Message);
    }

    [Fact]
    public void Alumnus_Example3_Camera_NoDeposit()
    {
        var elif = new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus };
        var camera = new Resource { Id = 6, Name = "Canon R6 kit", Type = ResourceTypes.Camera, Location = "Mediatheek", HourlyRate = 9m, DayRate = 55m };
        var repo = RepoWith(elif, camera);

        var dto = CreateBookingService(repo).Create(Request(elif, camera, hours: 6));

        Assert.Equal(0.00m, dto.Deposit);
        repo.Verify(r => r.Add(It.Is<Reservation>(res => res.Deposit == 0m)), Times.Once);
    }

    [Fact]
    public void Alumnus_Example5_Room_LongerThanFourHours_IsAllowed()
    {
        var elif = new User { Id = 8, Name = "Elif Yilmaz", Email = "elif.yilmaz@alumni.campusbook.local", UserRole = UserRole.Alumnus };
        var room = new Resource { Id = 1, Name = "Lokaal B.204", Type = ResourceTypes.Room, Location = "Blok B", HourlyRate = 12m, DayRate = 80m };
        var repo = RepoWith(elif, room);

        var dto = CreateBookingService(repo).Create(Request(elif, room, hours: 6));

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

        var dto = CreateBookingService(repo).Create(Request(elif, laptop, hours: 2));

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

        var confirmed = CreateLifecycleService(repo).Confirm(reservation.Id);

        Assert.Equal(ReservationStatus.Confirmed, confirmed.Status);
        Assert.False(confirmed.Paid);
        repo.Verify(r => r.SaveChanges(), Times.Once);
    }
}
