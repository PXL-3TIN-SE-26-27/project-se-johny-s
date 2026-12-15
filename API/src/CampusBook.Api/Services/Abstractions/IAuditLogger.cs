namespace CampusBook.Api.Services.Abstractions;

public interface IAuditLogger
{
    void Log(string action, int reservationId, int userId, string extra = "");
}
