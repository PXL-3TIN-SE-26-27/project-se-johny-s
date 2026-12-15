using CampusBook.Api.Infrastructure;
using CampusBook.Api.Models;

namespace CampusBook.Api.Services.Reservations;

public class ReservationNotificationService
{
    public void SendReservationReceived(
        Reservation reservation,
        User user,
        Resource resource)
    {
        var mailer = new SmtpMailer("smtp.campus.local");

        mailer.Send(
            user.Email,
            "CampusBook: reservation received",
            "Hi " + user.Name + ",\n\nWe received your reservation #" +
            reservation.Id + " for " + resource.Name +
            " on " + reservation.Start.ToString("dd/MM/yyyy HH:mm") +
            ".\nPrice: EUR " + reservation.Price +
            (reservation.Deposit > 0
                ? "\nDeposit: EUR " + reservation.Deposit
                : "") +
            "\n\nCampusBook");
    }

    public void SendReservationPickedUp(
        Reservation reservation,
        User user,
        Resource resource)
    {
        var returnBy = reservation.ExtendedReturn
            ? reservation.End.AddHours(12)
            : reservation.End;

        var mailer = new SmtpMailer("smtp.campus.local");
        mailer.Send(
            user.Email,
            "CampusBook: " + resource.Name + " picked up",
            "Please return it before " + returnBy.ToString("dd/MM/yyyy HH:mm") + ".");
    }

    public void SendReservationReturned(
        Reservation reservation,
        User user,
        Resource resource)
    {
        var mailer = new SmtpMailer("smtp.campus.local");

        mailer.Send(
            user.Email,
            "CampusBook: thanks for returning " + resource.Name,
            "Your reservation #" + reservation.Id + " is closed." +
            (reservation.Deposit > 0
                ? " Your deposit will be refunded."
                : ""));
    }

    public void SendReservationCancelled(
        Reservation reservation,
        User user,
        decimal cancellationFee)
    {
        var mailer = new SmtpMailer("smtp.campus.local");

        mailer.Send(
            user.Email,
            "CampusBook: reservation cancelled",
            "Your reservation #" + reservation.Id + " has been cancelled." +
            (cancellationFee > 0
                ? " A fee of EUR " + cancellationFee + " was charged."
                : ""));
    }

    public void SendPaymentReceived(
        Reservation reservation,
        User user,
        decimal amount)
    {
        var mailer = new SmtpMailer("smtp.campus.local");

        mailer.Send(
            user.Email,
            "CampusBook: payment received",
            "We received EUR " + amount + " for reservation #" +
            reservation.Id + ". Reference: " + reservation.PaymentRef);
    }
}
