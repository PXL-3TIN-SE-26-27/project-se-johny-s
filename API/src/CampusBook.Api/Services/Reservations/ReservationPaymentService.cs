using CampusBook.Api.Services.Abstractions;

namespace CampusBook.Api.Services.Reservations;

public class ReservationPaymentService(IPaymentGateway paymentGateway)
{
    public string Charge(int reservationId, decimal amount)
    {
        var payment = paymentGateway.Charge(amount, "R" + reservationId);

        return payment.Status switch
        {
            PaymentStatus.Succeeded => payment.TransactionId,
            PaymentStatus.Unavailable => throw new InvalidOperationException(
                "Payment provider did not answer, try again"),
            PaymentStatus.Declined => throw new InvalidOperationException("Payment declined"),
            PaymentStatus.InvalidAmount => throw new ArgumentException("Invalid amount"),
            _ =>
                throw new InvalidOperationException(
                    "Payment failed: " + payment.Error)
        };
    }

    public bool TryRefund(
        string paymentReference,
        decimal amount,
        out string error)
    {
        var refund = paymentGateway.Refund(paymentReference, amount);

        if (refund.Succeeded)
        {
            error = null;
            return true;
        }

        error = refund.Error;
        return false;
    }
}
