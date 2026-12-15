using System.Globalization;
using CampusBook.Api.Infrastructure;

namespace CampusBook.Api.Services.Reservations;

public class ReservationPaymentService
{
    public string Charge(int reservationId, decimal amount)
    {
        var gateway = new LegacyPayGateway();
        int code;

        try
        {
            code = gateway.Charge(
                AppConfig.Instance.MerchantId,
                ToCents(amount),
                "R" + reservationId);
        }
        catch (TimeoutException)
        {
            throw new InvalidOperationException(
                "Payment provider did not answer, try again");
        }

        switch (code)
        {
            case LegacyPayGateway.OK:
                return gateway.LastTransactionId;
            case LegacyPayGateway.DECLINED:
                throw new InvalidOperationException("Payment declined");
            case LegacyPayGateway.BAD_AMOUNT:
                throw new ArgumentException("Invalid amount");
            default:
                throw new InvalidOperationException(
                    "Payment failed: " + gateway.LastError);
        }
    }

    public bool TryRefund(
        string paymentReference,
        decimal amount,
        out string error)
    {
        var gateway = new LegacyPayGateway();
        var code = gateway.Refund(
            AppConfig.Instance.MerchantId,
            paymentReference,
            ToCents(amount));

        if (code == LegacyPayGateway.OK)
        {
            error = null;
            return true;
        }

        error = gateway.LastError;
        return false;
    }

    private static string ToCents(decimal amount)
    {
        return ((int)(amount * 100)).ToString(CultureInfo.InvariantCulture);
    }
}
