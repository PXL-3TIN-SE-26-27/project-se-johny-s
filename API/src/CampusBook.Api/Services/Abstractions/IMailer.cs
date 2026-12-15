namespace CampusBook.Api.Services.Abstractions;

public interface IMailer
{
    void Send(string to, string subject, string body);
}
