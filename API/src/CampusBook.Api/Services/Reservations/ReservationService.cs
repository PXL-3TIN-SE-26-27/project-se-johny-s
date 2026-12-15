using System.Globalization;
using CampusBook.Api.Data;
using CampusBook.Api.Infrastructure;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Models.Mappers;

namespace CampusBook.Api.Services.Reservations;

public class ReservationService(
    IReservationRepository repo,
    PriceCalculator calc,
    ReservationValidator validator,
    ReservationPricingService pricingService,
    ReservationNotificationService notificationService,
    ReservationPaymentService paymentService)
{
    public List<ResourceAvailabilityDto> GetAvailability(DateTime date)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var resources = repo.GetAllResources();
        var reservations = repo.GetByDateRange(dayStart, dayEnd)
            .Where(r => r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.Returned)
            .ToList();

        return resources
            .Select(resource => ReservationMapper.ToAvailabilityDto(
                resource,
                reservations.Where(r => r.ResourceId == resource.Id),
                dayStart,
                dayEnd))
            .ToList();
    }

    public ReservationDto Create(CreateReservationRequest request)
    {
        if (request == null)
            throw new ArgumentException("Request is required");

        request.Validate();

        var user = repo.GetUser(request.UserId);

        var resource = repo.GetResource(request.ResourceId);

        validator.ValidateCreation(request, user, resource);

        var reservation = ReservationMapper.ToEntity(request);
        reservation.UserId = user.Id;
        reservation.Status = ReservationStatus.Pending;
        reservation.CreatedAt = DateTime.Now;

        resource.Reserve(reservation);
        pricingService.ApplyPricing(reservation, resource, user);

        repo.Add(reservation);
        repo.SaveChanges();

        notificationService.SendReservationReceived(reservation, user, resource);
        new FileAuditLogger().Log(
            "CREATE", reservation.Id, user.Id, resource.Name);

        return ReservationMapper.ToDto(reservation, resource);
    }

    public Reservation Confirm(int id)
    {
        var reservation = repo.GetById(id);

        if (reservation.Status != ReservationStatus.Pending)
        {
            throw new InvalidOperationException(
                "Only pending reservations can be confirmed");
        }

        var user = repo.GetUser(reservation.UserId);

        if (user.UserRole == UserRole.Student &&
            !reservation.Paid &&
            reservation.Price + reservation.Deposit > 0)
        {
            throw new InvalidOperationException(
                "Reservation must be paid before it can be confirmed");
        }

        reservation.Status = ReservationStatus.Confirmed;

        repo.Update(reservation);
        repo.SaveChanges();

        return reservation;
    }

    public Reservation CheckOut(int id)
    {
        var reservation = repo.GetById(id);
        var now = DateTime.Now;

        validator.ValidateCheckout(reservation, now);

        reservation.Status = ReservationStatus.CheckedOut;
        reservation.CheckedOutAt = now;

        repo.Update(reservation);
        repo.SaveChanges();

        var user = repo.GetUser(reservation.UserId);
        notificationService.SendReservationPickedUp(
            reservation, user, reservation.Resource);

        new FileAuditLogger().Log("CHECKOUT", reservation.Id, user.Id);

        return reservation;
    }

    public Reservation Return(int id)
    {
        var reservation = repo.GetById(id);

        if (reservation.Status != ReservationStatus.CheckedOut)
        {
            throw new InvalidOperationException(
                "Only checked out reservations can be returned");
        }

        reservation.Status = ReservationStatus.Returned;
        reservation.ReturnedAt = DateTime.Now;

        var allowedReturnTime = reservation.ExtendedReturn
            ? reservation.End.AddHours(12)
            : reservation.End.AddMinutes(15);

        if (reservation.ReturnedAt > allowedReturnTime)
        {
            var lateHours = (decimal)Math.Ceiling(
                (reservation.ReturnedAt.Value - allowedReturnTime).TotalHours);

            reservation.Price += lateHours * 5m;

            reservation.Notes = (reservation.Notes ?? "") +
                                " [late " + lateHours + "h]";
        }

        if (reservation.Deposit > 0 && reservation.Paid)
        {
            if (!paymentService.TryRefund(
                    reservation.PaymentRef,
                    reservation.Deposit,
                    out var error))
            {
                reservation.Notes = (reservation.Notes ?? "") +
                    " [deposit refund failed: " + error + "]";
            }
        }

        repo.Update(reservation);
        repo.SaveChanges();

        var user = repo.GetUser(reservation.UserId);
        notificationService.SendReservationReturned(
            reservation, user, reservation.Resource);

        new FileAuditLogger().Log(
            "RETURN", reservation.Id, user.Id, reservation.Notes);

        return reservation;
    }

    public Reservation Cancel(int id)
    {
        var reservation = repo.GetById(id);
        validator.ValidateCancellation(reservation);

        var fee = calc.CancellationFee(reservation);

        if (reservation.Paid && reservation.PaymentRef != "FREE")
        {
            var refund = reservation.Price + reservation.Deposit - fee;

            if (refund > 0)
            {
                if (!paymentService.TryRefund(
                        reservation.PaymentRef,
                        refund,
                        out var error))
                {
                    throw new InvalidOperationException(
                        "Refund failed: " + error);
                }
            }
        }

        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAt = DateTime.Now;

        if (fee > 0)
        {
            reservation.Notes = (reservation.Notes ?? "") +
                                " [cancellation fee " + fee + "]";
        }

        repo.Update(reservation);
        repo.SaveChanges();

        var user = repo.GetUser(reservation.UserId);
        notificationService.SendReservationCancelled(reservation, user, fee);

        new FileAuditLogger().Log(
            "CANCEL",
            reservation.Id,
            user.Id,
            fee.ToString(CultureInfo.InvariantCulture));

        return reservation;
    }

    public Reservation Pay(int reservationID)
    {
        var reservation = repo.GetById(reservationID);
        validator.ValidatePayment(reservation);

        var total = reservation.Price + reservation.Deposit;

        if (total == 0)
        {
            reservation.Paid = true;
            reservation.PaymentRef = "FREE";

            repo.Update(reservation);
            repo.SaveChanges();

            return reservation;
        }

        reservation.PaymentRef = paymentService.Charge(reservation.Id, total);
        reservation.Paid = true;

        repo.Update(reservation);
        repo.SaveChanges();

        var user = repo.GetUser(reservation.UserId);
        notificationService.SendPaymentReceived(reservation, user, total);

        new FileAuditLogger().Log(
            "PAY", reservation.Id, user.Id, reservation.PaymentRef);

        return reservation;
    }

    public List<ReservationDto> GetForUser(int userId)
    {
        return repo.GetByUser(userId)
            .Select(r => ToDto(r, r.Resource))
            .ToList();
    }

    public List<ReservationDto> GetOverdue()
    {
        return repo.GetOverdue(DateTime.Now)
            .Select(r => ToDto(r, r.Resource))
            .ToList();
    }

    public int SendReminders()
    {
        var tomorrow = DateTime.Today.AddDays(1);

        var reservations = repo.GetByDateRange(tomorrow, tomorrow.AddDays(1))
            .Where(r =>
                r.Status == ReservationStatus.Confirmed &&
                r.Start >= tomorrow)
            .ToList();

        int count = 0;

        foreach (var reservation in reservations)
        {
            var user = repo.GetUser(reservation.UserId);
            var resource = repo.GetResource(reservation.ResourceId);

            var mailer = new SmtpMailer("smtp.campus.local");

            mailer.Send(
                user.Email,
                "CampusBook: reminder",
                "Tomorrow at " + reservation.Start.ToString("HH:mm") +
                " you can pick up " + resource.Name +
                " at " + resource.Location + ".");

            count++;
        }

        new FileAuditLogger().Log(
            "REMINDERS", 0, 0, count.ToString());

        return count;
    }

    private ReservationDto ToDto(Reservation reservation, Resource resource)
    {
        return ReservationMapper.ToDto(reservation, resource);
    }
}
