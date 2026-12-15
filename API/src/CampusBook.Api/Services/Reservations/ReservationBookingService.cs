using CampusBook.Api.Data;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Models.Mappers;
using CampusBook.Api.Options;
using CampusBook.Api.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace CampusBook.Api.Services.Reservations;

public class ReservationBookingService(
    IReservationRepository repo,
    ReservationValidator validator,
    ReservationPricingService pricingService,
    ReservationNotificationService notificationService,
    IAuditLogger auditLogger,
    IOptions<ReservationOptions> options,
    TimeProvider timeProvider)
{
    private readonly ReservationOptions _reservationOptions = options.Value;
    private DateTime Now => timeProvider.GetLocalNow().DateTime;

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

        request.Validate(_reservationOptions.MaxHours, Now);

        var user = repo.GetUser(request.UserId);
        var resource = repo.GetResource(request.ResourceId);

        validator.ValidateCreation(request, user, resource);

        var reservation = ReservationMapper.ToEntity(request);
        reservation.UserId = user.Id;
        reservation.Status = ReservationStatus.Pending;
        reservation.CreatedAt = Now;

        resource.Reserve(reservation);
        pricingService.ApplyPricing(reservation, resource, user);

        repo.Add(reservation);
        repo.SaveChanges();

        notificationService.SendReservationReceived(reservation, user, resource);
        auditLogger.Log("CREATE", reservation.Id, user.Id, resource.Name);

        return ReservationMapper.ToDto(reservation, resource);
    }
}
