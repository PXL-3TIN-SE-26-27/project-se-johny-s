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
}
