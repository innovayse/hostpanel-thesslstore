using System.Text.Json.Serialization;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// An order as the API answers it (the vendor's <c>OrderResponse</c> model), with the members the plugin reads. The CNAME members are not in the vendor's model and are read under the names of <see cref="TheSslStoreUnverifiedWire"/>.
/// </summary>
internal sealed class TheSslStoreOrderWire : TheSslStoreAnswerWire
{
    /// <summary>Gets the vendor's order id.</summary>
    [JsonPropertyName("TheSSLStoreOrderID")]
    public string? TheSslStoreOrderId { get; init; }

    /// <summary>Gets the reseller's reference of the order.</summary>
    [JsonPropertyName("CustomOrderID")]
    public string? CustomOrderId { get; init; }

    /// <summary>Gets the status of the order.</summary>
    [JsonPropertyName("OrderStatus")]
    public TheSslStoreOrderStatusWire? OrderStatus { get; init; }

    /// <summary>Gets the common name.</summary>
    [JsonPropertyName("CommonName")]
    public string? CommonName { get; init; }

    /// <summary>Gets the other names, as one text.</summary>
    [JsonPropertyName("DNSNames")]
    public string? DnsNames { get; init; }

    /// <summary>Gets the approver address of e-mail validation; personal data.</summary>
    [JsonPropertyName("ApproverEmail")]
    public string? ApproverEmail { get; init; }

    /// <summary>Gets the file name of HTTP validation.</summary>
    [JsonPropertyName("AuthFileName")]
    public string? AuthFileName { get; init; }

    /// <summary>Gets the file content of HTTP validation.</summary>
    [JsonPropertyName("AuthFileContent")]
    public string? AuthFileContent { get; init; }

    /// <summary>Gets the CNAME record name of DNS validation.</summary>
    [JsonPropertyName(TheSslStoreUnverifiedWire.CnameAuthName)]
    public string? CnameAuthName { get; init; }

    /// <summary>Gets the CNAME record target of DNS validation.</summary>
    [JsonPropertyName(TheSslStoreUnverifiedWire.CnameAuthValue)]
    public string? CnameAuthValue { get; init; }

    /// <summary>Gets the id of a refund request.</summary>
    [JsonPropertyName("RefundRequestID")]
    public string? RefundRequestId { get; init; }

    /// <summary>Gets a value indicating whether the refund is approved.</summary>
    [JsonPropertyName("isRefundApproved")]
    public bool IsRefundApproved { get; init; }
}
