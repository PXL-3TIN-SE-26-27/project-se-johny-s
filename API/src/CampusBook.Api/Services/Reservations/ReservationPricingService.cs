using CampusBook.Api.Models;

namespace CampusBook.Api.Services.Reservations;

public class ReservationPricingService(PriceCalculator calculator)
{
    public void ApplyPricing(
        Reservation reservation,
        Resource resource,
        User user)
    {
        reservation.Price = calculator.Calculate(
            resource,
            user,
            reservation.Start,
            reservation.End,
            reservation.Insurance,
            reservation.Delivery,
            reservation.Technician,
            reservation.Cleaning,
            reservation.ExtendedReturn);

        reservation.Deposit = CalculateDeposit(user, resource, reservation);
    }

    private static decimal CalculateDeposit(
        User user,
        Resource resource,
        Reservation reservation)
    {
        if (user.UserRole != UserRole.Student)
            return 0m;

        return resource.Type switch
        {
            ResourceTypes.Camera => 150m,
            ResourceTypes.Laptop when reservation.Delivery => 50m,
            _ => 0m
        };
    }
}
