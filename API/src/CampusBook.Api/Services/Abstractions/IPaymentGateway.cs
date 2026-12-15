namespace CampusBook.Api.Services.Abstractions;

public interface IPaymentGateway
{
    PaymentResult Charge(decimal amount, string reference);

    PaymentResult Refund(string transactionId, decimal amount);
}

public enum PaymentStatus
{
    Succeeded,
    Declined,
    InvalidAmount,
    Unavailable,
    Failed
}

public sealed record PaymentResult(PaymentStatus Status, string TransactionId = null, string Error = null)
{
    public bool Succeeded => Status == PaymentStatus.Succeeded;
}
