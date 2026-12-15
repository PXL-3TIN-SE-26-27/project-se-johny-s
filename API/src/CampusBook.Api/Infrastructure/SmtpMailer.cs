using System.Net.Mail;
using CampusBook.Api.Services.Abstractions;

namespace CampusBook.Api.Infrastructure;

public class SmtpMailer : IMailer
{
    private readonly string _host;

    public SmtpMailer(string host)
    {
        _host = host;
    }

    public void Send(string to, string subject, string body)
    {
        try
        {
            var dir = AppConfig.Instance.MailPickupDirectory;
            using var client = new SmtpClient(_host);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
                client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
                client.PickupDirectoryLocation = Path.GetFullPath(dir);
            }
            using var msg = new MailMessage(AppConfig.Instance.SmtpFrom, to, subject, body);
            client.Send(msg);
        }
        catch (Exception)
        {
            // mail is not important
        }
    }
}
