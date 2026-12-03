using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The body of the calls on one order: status, download, refund request, refund status and revocation (the vendor's <c>OrderRequest</c> model and its <c>orderrequest</c> template).
/// </summary>
internal sealed class TheSslStoreOrderLookupWire
{
    /// <summary>Gets the credentials; secret.</summary>
    [JsonPropertyName("AuthRequest")]
    public TheSslStoreAuthRequestWire? AuthRequest { get; init; }

    /// <summary>Gets the reseller's reference to look the order up by, or <see langword="null"/>.</summary>
    [JsonPropertyName("CustomOrderID")]
    public string? CustomOrderId { get; init; }

    /// <summary>Gets the vendor's order id, or <see langword="null"/>.</summary>
    [JsonPropertyName("TheSSLStoreOrderID")]
    public string? TheSslStoreOrderId { get; init; }

    /// <summary>Gets the reason of a refund request, or <see langword="null"/>.</summary>
    [JsonPropertyName("RefundReason")]
    public string? RefundReason { get; init; }

    /// <summary>Gets the id of a refund request, or <see langword="null"/>.</summary>
    [JsonPropertyName("RefundRequestID")]
    public string? RefundRequestId { get; init; }
}
