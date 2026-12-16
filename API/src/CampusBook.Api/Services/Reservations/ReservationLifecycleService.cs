using System.Globalization;
using CampusBook.Api.Data;
using CampusBook.Api.Models;
using CampusBook.Api.Services.Abstractions;

namespace CampusBook.Api.Services.Reservations;

public class ReservationLifecycleService(
    IReservationRepository repo,
    PriceCalculator calc,
    ReservationValidator validator,
    ReservationNotificationService notificationService,
    ReservationPaymentService paymentService,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private DateTime Now => timeProvider.GetLocalNow().DateTime;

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
        var now = Now;

        validator.ValidateCheckout(reservation, now);

        reservation.Status = ReservationStatus.CheckedOut;
        reservation.CheckedOutAt = now;

        repo.Update(reservation);
        repo.SaveChanges();

        var user = repo.GetUser(reservation.UserId);
        notificationService.SendReservationPickedUp(
            reservation, user, reservation.Resource);

        auditLogger.Log("CHECKOUT", reservation.Id, user.Id);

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
        reservation.ReturnedAt = Now;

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

        auditLogger.Log(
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
        reservation.CancelledAt = Now;

        if (fee > 0)
        {
            reservation.Notes = (reservation.Notes ?? "") +
                                " [cancellation fee " + fee + "]";
        }

        repo.Update(reservation);
        repo.SaveChanges();

        var user = repo.GetUser(reservation.UserId);
        notificationService.SendReservationCancelled(reservation, user, fee);

        auditLogger.Log(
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

        auditLogger.Log(
            "PAY", reservation.Id, user.Id, reservation.PaymentRef);

        return reservation;
    }
}
