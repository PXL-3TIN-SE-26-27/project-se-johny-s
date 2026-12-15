using CampusBook.Api.Data;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Models.Mappers;
using CampusBook.Api.Services.Abstractions;

namespace CampusBook.Api.Services.Reservations;

public class ReservationQueryService(
    IReservationRepository repo,
    ReservationNotificationService notificationService,
    IAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    private DateTime Now => timeProvider.GetLocalNow().DateTime;

    public List<ReservationDto> GetForUser(int userId)
    {
        return repo.GetByUser(userId)
            .Select(reservation => ReservationMapper.ToDto(
                reservation, reservation.Resource))
            .ToList();
    }

    public List<ReservationDto> GetOverdue()
    {
        return repo.GetOverdue(Now)
            .Select(reservation => ReservationMapper.ToDto(
                reservation, reservation.Resource))
            .ToList();
    }

    public int SendReminders()
    {
        var tomorrow = Now.Date.AddDays(1);

        var reservations = repo.GetByDateRange(tomorrow, tomorrow.AddDays(1))
            .Where(reservation =>
                reservation.Status == ReservationStatus.Confirmed &&
                reservation.Start >= tomorrow)
            .ToList();

        int count = 0;

        foreach (var reservation in reservations)
        {
            var user = repo.GetUser(reservation.UserId);
            var resource = repo.GetResource(reservation.ResourceId);

            notificationService.SendReservationReminder(
                reservation, user, resource);

            count++;
        }

        auditLogger.Log("REMINDERS", 0, 0, count.ToString());

        return count;
    }
}
