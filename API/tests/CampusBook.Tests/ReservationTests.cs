using CampusBook.Api.Data;
using CampusBook.Api.Models;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Abstractions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Tests;

public sealed class ReservationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly CampusDbContext _db;
    private readonly FakeMailer _mailer = new();
    private readonly FakeAuditLogger _auditLogger = new();
    private readonly FakePaymentGateway _paymentGateway = new();
    private readonly ReservationService _service;

    public ReservationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<CampusDbContext>().UseSqlite(_connection).Options;
        _db = new CampusDbContext(options);
        _db.Database.EnsureCreated();

        _service = new ReservationService(
            new ReservationRepository(_db),
            TestPricing.CreateCalculator(),
            _mailer,
            _auditLogger,
            _paymentGateway);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private Reservation AddPendingReservation(decimal price, decimal deposit = 0m)
    {
        var reservation = new Reservation
        {
            UserId = 1,
            ResourceId = 3,
            Start = new DateTime(2030, 1, 8, 10, 0, 0),
            End = new DateTime(2030, 1, 8, 12, 0, 0),
            Status = ReservationStatus.Pending,
            Price = price,
            Deposit = deposit,
            CreatedAt = DateTime.Now
        };
        _db.Reservations.Add(reservation);
        _db.SaveChanges();
        return reservation;
    }

    [Fact]
    public void Reservation_CanBeCreated()
    {
        var r = new Reservation();
        Assert.NotNull(r);
    }

    [Fact]
    public void Cancel_PendingReservation_SetsStatus()
    {
        var reservation = AddPendingReservation(8m);

        _service.Cancel(reservation.Id);

        Assert.Equal(ReservationStatus.Cancelled, _db.Reservations.Find(reservation.Id).Status);
        Assert.Single(_mailer.Sent);
        Assert.Equal(["CANCEL"], _auditLogger.Actions);
    }

    [Fact]
    public void Pay_Succeeds_ChargesPriceAndDeposit_AndStoresTransactionId()
    {
        var reservation = AddPendingReservation(8m, deposit: 50m);

        var paid = _service.Pay(reservation.Id);

        Assert.True(paid.Paid);
        Assert.Equal("PL-TEST", paid.PaymentRef);
        Assert.Equal([58m], _paymentGateway.Charges);
        Assert.Equal("CampusBook: payment received", _mailer.Sent.Single().Subject);
    }

    [Fact]
    public void Pay_Declined_Throws_AndLeavesReservationUnpaid()
    {
        var reservation = AddPendingReservation(8m);
        _paymentGateway.NextResult = new PaymentResult(PaymentStatus.Declined, Error: "E101 limit exceeded");

        Assert.Throws<InvalidOperationException>(() => _service.Pay(reservation.Id));

        Assert.False(_db.Reservations.Find(reservation.Id).Paid);
        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public void Pay_ProviderUnavailable_ThrowsRetryMessage()
    {
        var reservation = AddPendingReservation(8m);
        _paymentGateway.NextResult = new PaymentResult(PaymentStatus.Unavailable);

        var ex = Assert.Throws<InvalidOperationException>(() => _service.Pay(reservation.Id));

        Assert.Equal("Payment provider did not answer, try again", ex.Message);
    }
}
