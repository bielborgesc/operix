namespace Operix.Application.DTOs;

/// <summary>
/// Maximum sizes accepted from clients. They stop oversized payloads at the API boundary;
/// the business rules themselves stay in the domain and use cases.
/// </summary>
public static class FieldLimits
{
    public const int Name = 200;
    public const int Email = 254;
    public const int Password = 128;
    public const int Token = 200;
    public const int Phone = 30;
    public const int Document = 20;
    public const int ShortText = 100;
    public const int Description = 2_000;
    public const int Notes = 5_000;
    public const int ZipCode = 10;
    public const int State = 2;
    public const int MaxItems = 200;
    public const int Sku = 60;
    public const int MaxPayments = 10;
    public const int MaxVariantAttributes = 10;

    /// <summary>A data URL of a ~500 KB image is about 700,000 characters.</summary>
    public const int LogoDataUrl = 750_000;

    public const double MinMoney = 0;
    public const double MaxMoney = 999_999_999.99;
    public const double MinPositiveMoney = 0.01;
    public const double MaxQuantity = 1_000_000;
    public const double MinPositiveQuantity = 0.001;
}
