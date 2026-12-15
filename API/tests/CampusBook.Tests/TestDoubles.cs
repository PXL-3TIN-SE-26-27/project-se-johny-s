using CampusBook.Api.Services.Abstractions;

namespace CampusBook.Tests;

internal class FakeMailer : IMailer
{
    public List<(string To, string Subject, string Body)> Sent { get; } = new();

    public void Send(string to, string subject, string body)
    {
        Sent.Add((to, subject, body));
    }
}

internal class FakeAuditLogger : IAuditLogger
{
    public List<string> Actions { get; } = new();

    public void Log(string action, int reservationId, int userId, string extra = "")
    {
        Actions.Add(action);
    }
}

internal class FakePaymentGateway : IPaymentGateway
{
    public PaymentResult NextResult { get; set; } = new(PaymentStatus.Succeeded, "PL-TEST");
    public List<decimal> Charges { get; } = new();
    public List<decimal> Refunds { get; } = new();

    public PaymentResult Charge(decimal amount, string reference)
    {
        Charges.Add(amount);
        return NextResult;
    }

    public PaymentResult Refund(string transactionId, decimal amount)
    {
        Refunds.Add(amount);
        return NextResult;
    }
}
