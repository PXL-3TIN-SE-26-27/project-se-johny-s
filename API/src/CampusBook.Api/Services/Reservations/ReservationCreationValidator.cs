using CampusBook.Api.Data;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;

namespace CampusBook.Api.Services.Reservations;

public class ReservationCreationValidator(IReservationRepository repo)
{
    public void Validate(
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
}
