using CampusBook.Api.Data;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;

namespace CampusBook.Api.Services.Reservations;

public class ReservationValidator(IReservationRepository repo)
{
    public void ValidateCreation(
        CreateReservationRequest request,
        User user,
        Resource resource)
    {
        if (user.UserRole == UserRole.Student &&
            resource.Type == ResourceTypes.Room &&
            (request.End - request.Start).TotalHours > 4)
        {
            throw new ArgumentException(
                "Students can book a room for at most 4 hours");
        }

        if (request.Delivery && !resource.CanBeDelivered())
        {
            throw new ArgumentException("This resource cannot be delivered");
        }

        if (repo.HasOverlap(resource.Id, request.Start, request.End))
        {
            throw new InvalidOperationException(
                "Resource is already booked in this period");
        }

        if (user.UserRole == UserRole.Student)
        {
            var openReservations = repo.GetByUser(user.Id)
                .Count(reservation =>
                    reservation.Status == ReservationStatus.Pending ||
                    reservation.Status == ReservationStatus.Confirmed ||
                    reservation.Status == ReservationStatus.CheckedOut);

            if (openReservations >= 3)
            {
                throw new InvalidOperationException(
                    "Students can have at most 3 open reservations");
            }
        }
    }

    public void ValidateCheckout(Reservation reservation, DateTime now)
    {
        if (reservation.Status == ReservationStatus.Pending)
        {
            throw new InvalidOperationException(
                "Reservation is not confirmed yet");
        }

        if (reservation.Status != ReservationStatus.Confirmed)
        {
            throw new InvalidOperationException(
                "Cannot check out a reservation with status " + reservation.Status);
        }

        if (now < reservation.Start.AddMinutes(-30))
        {
            throw new InvalidOperationException(
                "Too early, check out is possible 30 minutes before start");
        }

        if (now > reservation.End)
        {
            throw new InvalidOperationException("Reservation period is over");
        }

        if (reservation.Deposit > 0 && !reservation.Paid)
        {
            throw new InvalidOperationException("Deposit not paid");
        }
    }

    public void ValidateCancellation(Reservation reservation)
    {
        if (reservation.Status == ReservationStatus.Cancelled)
        {
            throw new InvalidOperationException("Reservation is already cancelled");
        }

        if (reservation.Status == ReservationStatus.CheckedOut)
        {
            throw new InvalidOperationException("Item is checked out, return it first");
        }
    }

    public void ValidatePayment(Reservation reservation)
    {
        if (reservation.Paid)
        {
            throw new InvalidOperationException("Reservation is already paid");
        }

        if (reservation.Status is ReservationStatus.Cancelled
            or ReservationStatus.Returned)
        {
            throw new InvalidOperationException(
                "Cannot pay a reservation with status " + reservation.Status);
        }
    }
}
