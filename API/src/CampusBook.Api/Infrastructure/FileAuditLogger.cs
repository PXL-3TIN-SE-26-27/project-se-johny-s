using CampusBook.Api.Options;
using CampusBook.Api.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace CampusBook.Api.Infrastructure;

public class FileAuditLogger(IOptions<AuditOptions> options, TimeProvider timeProvider) : IAuditLogger
{
    private readonly string _logPath = options.Value.LogPath;

    public void Log(string action, int reservationId, int userId, string extra = "")
    {
        var line = timeProvider.GetLocalNow().ToString("yyyy-MM-dd HH:mm:ss") + "|" + action + "|" + reservationId + "|" + userId + "|" + extra;
        try
        {
            File.AppendAllText(_logPath, line + Environment.NewLine);
        }
        catch
        {
        }
    }
}
