using System.Globalization;
using CampusBook.Api.Options;
using CampusBook.Api.Services.Abstractions;
using Microsoft.Extensions.Options;

namespace CampusBook.Api.Infrastructure;

/// <summary>
/// Adapter around the vendor-supplied <see cref="LegacyPayGateway"/>, which we may not modify.
/// Hides its integer result codes, LastError state, string amounts in cents and timeout exception.
/// </summary>
public class LegacyPayGatewayWrapper(IOptions<PaymentOptions> options) : IPaymentGateway
{
    private readonly string _merchantId = options.Value.MerchantId;

    public PaymentResult Charge(decimal amount, string reference)
    {
        // LegacyPayGateway keeps the result of the last call in instance state, so use one per call.
        var gateway = new LegacyPayGateway();
        try
        {
            var code = gateway.Charge(_merchantId, ToCents(amount), reference);
            return ToResult(code, gateway);
        }
        catch (TimeoutException)
        {
            return new PaymentResult(PaymentStatus.Unavailable, Error: "Payment provider did not answer");
        }
    }

    public PaymentResult Refund(string transactionId, decimal amount)
    {
        var gateway = new LegacyPayGateway();
        try
        {
            var code = gateway.Refund(_merchantId, transactionId, ToCents(amount));
            return ToResult(code, gateway);
        }
        catch (TimeoutException)
        {
            return new PaymentResult(PaymentStatus.Unavailable, Error: "Payment provider did not answer");
        }
    }

    private static PaymentResult ToResult(int code, LegacyPayGateway gateway)
    {
        return code switch
        {
            LegacyPayGateway.OK => new PaymentResult(PaymentStatus.Succeeded, gateway.LastTransactionId),
            LegacyPayGateway.DECLINED => new PaymentResult(PaymentStatus.Declined, Error: gateway.LastError),
            LegacyPayGateway.BAD_AMOUNT => new PaymentResult(PaymentStatus.InvalidAmount, Error: gateway.LastError),
            _ => new PaymentResult(PaymentStatus.Failed, Error: gateway.LastError)
        };
    }

    private static string ToCents(decimal amount)
    {
        return ((long)Math.Round(amount * 100, MidpointRounding.AwayFromZero))
            .ToString(CultureInfo.InvariantCulture);
    }
}
