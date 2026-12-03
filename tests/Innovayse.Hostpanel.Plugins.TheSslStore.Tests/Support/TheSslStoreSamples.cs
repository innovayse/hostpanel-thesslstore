using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

/// <summary>
/// Reply bodies shaped after the vendor's own response models (TheSSLStore-Reseller/TheSSLStore-White-Label,
/// <c>RestAPIModels/Response</c>: <c>AuthResponse</c>, <c>ProductResponse</c> with <c>PricingInfo</c>, <c>OrderResponse</c>
/// with <c>OrderStatus</c>, <c>DownloadCertificateResponse</c> with <c>Certificates</c>). The values are synthetic: no real
/// partner, order, product code or certificate. The members marked unverified in the plugin's README are used only where a
/// test needs them and say so.
/// </summary>
internal static class TheSslStoreSamples
{
    /// <summary>The <c>AuthResponse</c> of an answer the API accepted.</summary>
    private const string Accepted = """{"isError":false,"Message":null,"Timestamp":"2026-12-01T10:00:00","ReplayToken":"hostpanel","InvokingPartnerCode":"sample"}""";

    /// <summary>A vendor sentence that must never reach a result, a log line or an exception.</summary>
    public const string VendorSentence = "Sample vendor sentence that must stay private";

    /// <summary>
    /// Builds a refusal: an HTTP 200 answer whose <c>AuthResponse.isError</c> is set.
    /// </summary>
    /// <returns>The body.</returns>
    public static string Error()
    {
        return """{"AuthResponse":{"isError":true,"Message":[""" + Json(VendorSentence) + """],"Timestamp":"2026-12-01T10:00:00","ReplayToken":"hostpanel","InvokingPartnerCode":"sample"}}""";
    }

    /// <summary>
    /// Builds the product query answer of the domain validated type: a single name product, a wildcard product and a SAN
    /// product, each with a one and a two year price.
    /// </summary>
    /// <returns>The body.</returns>
    public static string DomainValidatedProducts()
    {
        return "[" + string.Join(
            ",",
            Product("sample-dv", "Sample DV", 1, wildcard: false, san: false, 12.50m),
            Product("sample-dv-wildcard", "Sample DV Wildcard", 1, wildcard: true, san: false, 70m),
            Product("sample-dv-san", "Sample DV SAN", 1, wildcard: false, san: true, 30m)) + "]";
    }

    /// <summary>
    /// Builds the product query answer of the organization validated type: one product, and the single name DV product
    /// listed again, which the catalogue keeps once.
    /// </summary>
    /// <returns>The body.</returns>
    public static string OrganizationValidatedProducts()
    {
        return "[" + string.Join(
            ",",
            Product("sample-ov", "Sample OV", 3, wildcard: false, san: false, 55m),
            Product("sample-dv", "Sample DV", 3, wildcard: false, san: false, 12.50m)) + "]";
    }

    /// <summary>
    /// Builds the product query answer of the extended validation type: one product.
    /// </summary>
    /// <returns>The body.</returns>
    public static string ExtendedValidationProducts()
    {
        return "[" + Product("sample-ev", "Sample EV", 2, wildcard: false, san: false, 120m) + "]";
    }

    /// <summary>
    /// Builds an order answer.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="majorStatus">The status word.</param>
    /// <param name="customOrderId">The reseller's reference, or <see langword="null"/>.</param>
    /// <param name="approverEmail">The approver address, or <see langword="null"/>.</param>
    /// <param name="authFileName">The HTTP validation file name, or <see langword="null"/>.</param>
    /// <param name="authFileContent">The HTTP validation file content, or <see langword="null"/>.</param>
    /// <param name="dnsNames">The other names as one text, or <see langword="null"/>.</param>
    /// <returns>The body.</returns>
    public static string Order(
        string orderId,
        string majorStatus,
        string? customOrderId = null,
        string? approverEmail = null,
        string? authFileName = null,
        string? authFileContent = null,
        string? dnsNames = null)
    {
        return $$"""
            {
              "AuthResponse": {{Accepted}},
              "PartnerOrderID": "",
              "CustomOrderID": {{Json(customOrderId)}},
              "TheSSLStoreOrderID": {{Json(orderId)}},
              "VendorOrderID": "",
              "RefundRequestID": "",
              "isRefundApproved": false,
              "OrderStatus": { "isTinyOrder": false, "isTinyOrderClaimed": false, "MajorStatus": {{Json(majorStatus)}}, "MinorStatus": "" },
              "OrderAmount": "12.50",
              "CertificateStartDate": "",
              "CertificateEndDate": "",
              "CommonName": "www.example.test",
              "DNSNames": {{Json(dnsNames)}},
              "ApproverEmail": {{Json(approverEmail)}},
              "ProductName": "Sample DV",
              "AuthFileContent": {{Json(authFileContent)}},
              "AuthFileName": {{Json(authFileName)}}
            }
            """;
    }

    /// <summary>
    /// Builds the answer of a refund request or a refund status.
    /// </summary>
    /// <param name="refundRequestId">The vendor's request id.</param>
    /// <param name="approved">Whether the refund is approved.</param>
    /// <returns>The body.</returns>
    public static string Refund(string refundRequestId, bool approved)
    {
        return $$"""{"AuthResponse":{{Accepted}},"TheSSLStoreOrderID":"","RefundRequestID":{{Json(refundRequestId)}},"isRefundApproved":{{(approved ? "true" : "false")}}}""";
    }

    /// <summary>
    /// Builds a download answer with one file per text.
    /// </summary>
    /// <param name="files">The file texts.</param>
    /// <returns>The body.</returns>
    public static string Download(params string[] files)
    {
        var certificates = files.Select((content, index) => new Dictionary<string, string>
        {
            ["FileName"] = "file" + index + ".crt",
            ["FileContent"] = content,
        });
        var body = new Dictionary<string, object>
        {
            ["AuthResponse"] = JsonDocument.Parse(Accepted).RootElement,
            ["PartnerOrderID"] = string.Empty,
            ["CertificateStartDate"] = string.Empty,
            ["CertificateEndDate"] = string.Empty,
            ["CertificateStatus"] = "Active",
            ["ValidationStatus"] = "Validated",
            ["Certificates"] = certificates.ToList(),
        };
        return JsonSerializer.Serialize(body);
    }

    /// <summary>
    /// Builds one product of a product query answer.
    /// </summary>
    /// <param name="code">The product code.</param>
    /// <param name="name">The display name.</param>
    /// <param name="productType">The vendor's product type number.</param>
    /// <param name="wildcard">Whether it is a wildcard product.</param>
    /// <param name="san">Whether it takes SANs.</param>
    /// <param name="yearPrice">The price of twelve months; twenty four months cost twice that less one.</param>
    /// <returns>The JSON object.</returns>
    private static string Product(string code, string name, int productType, bool wildcard, bool san, decimal yearPrice)
    {
        var twoYears = (yearPrice * 2) - 1;
        return $$"""
            {
              "AuthResponse": {{Accepted}},
              "ProductCode": {{Json(code)}},
              "ProductName": {{Json(name)}},
              "CanbeReissued": true,
              "ReissueDays": 30,
              "PricingInfo": [
                { "NumberOfMonths": 12, "NumberOfServer": 1, "Price": {{yearPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "PricePerAdditionalSAN": 5, "PricePerAdditionalServer": 0, "SRP": 99 },
                { "NumberOfMonths": 24, "NumberOfServer": 1, "Price": {{twoYears.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "PricePerAdditionalSAN": 9, "PricePerAdditionalServer": 0, "SRP": 180 }
              ],
              "ProductType": {{productType}},
              "isWlidcard": {{(wildcard ? "true" : "false")}},
              "IsSanEnable": {{(san ? "true" : "false")}},
              "IsCompetitiveUpgradeSupported": false,
              "isNoOfServerFree": false,
              "VendorName": "SAMPLE"
            }
            """;
    }

    /// <summary>
    /// Writes a text as a JSON string, or <c>null</c>.
    /// </summary>
    /// <param name="value">The text, or <see langword="null"/>.</param>
    /// <returns>The JSON literal.</returns>
    private static string Json(string? value)
    {
        return JsonSerializer.Serialize(value);
    }
}
