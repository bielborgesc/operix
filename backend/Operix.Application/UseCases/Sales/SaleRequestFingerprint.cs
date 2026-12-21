using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Operix.Application.DTOs.Sales;

namespace Operix.Application.UseCases.Sales;

/// <summary>
/// SHA-256 of what a checkout request asks for. A repeated requestId is only a retry when the
/// fingerprint is the same; otherwise the client reused the id for a different sale.
/// </summary>
public static class SaleRequestFingerprint
{
    public static string Compute(CreateSaleRequest request)
    {
        var text = new StringBuilder()
            .Append("client=").Append(request.ClientId).Append(';')
            .Append("session=").Append(request.CashRegisterSessionId).Append(';')
            .Append("discount=").Append(Number(request.DiscountAmount)).Append(';');
        foreach (var item in request.Items)
            text.Append("item=").Append(item.ProductVariantId).Append(':').Append(Number(item.Quantity)).Append(';');
        foreach (var payment in request.Payments)
            text.Append("payment=").Append(payment.Method).Append(':').Append(Number(payment.Amount)).Append(';');

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    // 40, 40.0 and 40.00 are the same amount.
    private static string Number(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture);
}
