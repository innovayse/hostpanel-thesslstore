using System.Text.Json.Serialization;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The body of a reissue (the vendor's <c>ReissueOrderRequest</c> model and its <c>reissueorder</c> template). The validation indicators are sent under the names of <see cref="TheSslStoreUnverifiedWire"/>. It holds the credentials and the CSR, so it is never logged.
/// </summary>
internal sealed class TheSslStoreReissueWire
{
    /// <summary>Gets the credentials; secret.</summary>
    [JsonPropertyName("AuthRequest")]
    public TheSslStoreAuthRequestWire? AuthRequest { get; init; }

    /// <summary>Gets the vendor's order id.</summary>
    [JsonPropertyName("TheSSLStoreOrderID")]
    public string TheSslStoreOrderId { get; init; } = string.Empty;

    /// <summary>Gets the new CSR in PEM form.</summary>
    [JsonPropertyName("CSR")]
    public string Csr { get; init; } = string.Empty;

    /// <summary>Gets the web server type.</summary>
    [JsonPropertyName("WebServerType")]
    public string WebServerType { get; init; } = string.Empty;

    /// <summary>Gets the names of the reissued certificate besides the common name.</summary>
    [JsonPropertyName("DNSNames")]
    public List<string> DnsNames { get; init; } = [];

    /// <summary>Gets a value indicating whether the reissue is part of a renewal; always false.</summary>
    [JsonPropertyName("isRenewalOrder")]
    public bool IsRenewalOrder { get; init; }

    /// <summary>Gets the instructions for the vendor; always empty.</summary>
    [JsonPropertyName("SpecialInstructions")]
    public string SpecialInstructions { get; init; } = string.Empty;

    /// <summary>Gets the names changed; empty, the names are sent whole in <see cref="DnsNames"/>.</summary>
    [JsonPropertyName("EditSAN")]
    public List<TheSslStoreSanPairWire> EditSan { get; init; } = [];

    /// <summary>Gets the names removed; empty.</summary>
    [JsonPropertyName("DeleteSAN")]
    public List<TheSslStoreSanPairWire> DeleteSan { get; init; } = [];

    /// <summary>Gets the names added; empty.</summary>
    [JsonPropertyName("AddSAN")]
    public List<TheSslStoreSanPairWire> AddSan { get; init; } = [];

    /// <summary>Gets a value indicating whether the order is for a wildcard name.</summary>
    [JsonPropertyName("isWildCard")]
    public bool IsWildcard { get; init; }

    /// <summary>Gets the approver address of e-mail validation, or <see langword="null"/>.</summary>
    [JsonPropertyName("ReissueEmail")]
    public string? ReissueEmail { get; init; }

    /// <summary>Gets a value indicating whether HTTP file validation is asked for.</summary>
    [JsonPropertyName(TheSslStoreUnverifiedWire.FileAuthDvIndicator)]
    public bool FileAuthDvIndicator { get; init; }

    /// <summary>Gets a value indicating whether DNS CNAME validation is asked for.</summary>
    [JsonPropertyName(TheSslStoreUnverifiedWire.CnameAuthDvIndicator)]
    public bool CnameAuthDvIndicator { get; init; }
}
