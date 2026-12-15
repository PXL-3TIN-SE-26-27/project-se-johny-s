using System.Net.Mail;
using CampusBook.Api.Options;
using CampusBook.Api.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace CampusBook.Api.Infrastructure;

public class SmtpMailer(IOptions<MailOptions> options) : IMailer
{
    private readonly MailOptions _options = options.Value;

    public void Send(string to, string subject, string body)
    {
        try
        {
            var dir = _options.PickupDirectory;
            using var client = new SmtpClient(_options.Host);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
                client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
                client.PickupDirectoryLocation = Path.GetFullPath(dir);
            }
            using var msg = new MailMessage(_options.From, to, subject, body);
            client.Send(msg);
        }
        catch (Exception)
        {
            // mail is not important
        }
    }
}
