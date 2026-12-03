using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The body of the product query (the vendor's <c>ProductRequest</c> model and its <c>productservices</c> template).
/// </summary>
internal sealed class TheSslStoreProductQueryWire
{
    /// <summary>Gets the credentials; secret.</summary>
    [JsonPropertyName("AuthRequest")]
    public TheSslStoreAuthRequestWire? AuthRequest { get; init; }

    /// <summary>Gets the product code to filter by; empty for every product of the type.</summary>
    [JsonPropertyName("ProductCode")]
    public string ProductCode { get; init; } = string.Empty;

    /// <summary>Gets the product type to filter by.</summary>
    [JsonPropertyName("ProductType")]
    public int ProductType { get; init; }
}
