using System.Text.Json.Serialization;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The body of a new order (the vendor's <c>NewOrderRequest</c> model). The validation indicators are not in the vendor's model and are sent under the names of <see cref="TheSslStoreUnverifiedWire"/>. It holds the credentials, the CSR and personal data, so it is never logged.
/// </summary>
internal sealed class TheSslStoreNewOrderWire
{
    /// <summary>Gets the credentials; secret.</summary>
    [JsonPropertyName("AuthRequest")]
    public TheSslStoreAuthRequestWire? AuthRequest { get; init; }

    /// <summary>Gets the product code.</summary>
    [JsonPropertyName("ProductCode")]
    public string ProductCode { get; init; } = string.Empty;

    /// <summary>Gets the host's service reference, the idempotency key of the order.</summary>
    [JsonPropertyName("CustomOrderID")]
    public string CustomOrderId { get; init; } = string.Empty;

    /// <summary>Gets the term in months.</summary>
    [JsonPropertyName("ValidityPeriod")]
    public int ValidityPeriod { get; init; }

    /// <summary>Gets the number of server licences; always 1.</summary>
    [JsonPropertyName("ServerCount")]
    public int ServerCount { get; init; }

    /// <summary>Gets the CSR in PEM form.</summary>
    [JsonPropertyName("CSR")]
    public string Csr { get; init; } = string.Empty;

    /// <summary>Gets the common name.</summary>
    [JsonPropertyName("DomainName")]
    public string DomainName { get; init; } = string.Empty;

    /// <summary>Gets the web server type.</summary>
    [JsonPropertyName("WebServerType")]
    public string WebServerType { get; init; } = string.Empty;

    /// <summary>Gets the other names as one text, or <see langword="null"/> for none.</summary>
    [JsonPropertyName("DNSNames")]
    public string? DnsNames { get; init; }

    /// <summary>Gets a value indicating whether the order renews another.</summary>
    [JsonPropertyName("isRenewalOrder")]
    public bool IsRenewalOrder { get; init; }

    /// <summary>Gets the vendor's id of the order a renewal renews, or <see langword="null"/>.</summary>
    [JsonPropertyName("RelatedTheSSLStoreOrderID")]
    public string? RelatedOrderId { get; init; }

    /// <summary>Gets the approver address of e-mail validation, or <see langword="null"/>.</summary>
    [JsonPropertyName("ApproverEmail")]
    public string? ApproverEmail { get; init; }

    /// <summary>Gets a value indicating whether HTTP file validation is asked for.</summary>
    [JsonPropertyName(TheSslStoreUnverifiedWire.FileAuthDvIndicator)]
    public bool FileAuthDvIndicator { get; init; }

    /// <summary>Gets a value indicating whether DNS CNAME validation is asked for.</summary>
    [JsonPropertyName(TheSslStoreUnverifiedWire.CnameAuthDvIndicator)]
    public bool CnameAuthDvIndicator { get; init; }

    /// <summary>Gets the organization of an organization or extended validation order, or <see langword="null"/>; the API spells the member with an s.</summary>
    [JsonPropertyName("OrganisationInfo")]
    public TheSslStoreOrganizationInfoWire? OrganisationInfo { get; init; }

    /// <summary>Gets the administrative contact, or <see langword="null"/>.</summary>
    [JsonPropertyName("AdminContact")]
    public TheSslStoreContactWire? AdminContact { get; init; }

    /// <summary>Gets the technical contact, or <see langword="null"/>.</summary>
    [JsonPropertyName("TechnicalContact")]
    public TheSslStoreContactWire? TechnicalContact { get; init; }
}
