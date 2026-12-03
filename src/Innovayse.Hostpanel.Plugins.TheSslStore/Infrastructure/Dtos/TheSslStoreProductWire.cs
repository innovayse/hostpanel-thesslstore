using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// One product of the product query (the vendor's <c>ProductResponse</c> model).
/// </summary>
internal sealed class TheSslStoreProductWire : TheSslStoreAnswerWire
{
    /// <summary>Gets the product code.</summary>
    [JsonPropertyName("ProductCode")]
    public string? ProductCode { get; init; }

    /// <summary>Gets the display name.</summary>
    [JsonPropertyName("ProductName")]
    public string? ProductName { get; init; }

    /// <summary>Gets the vendor's product type number.</summary>
    [JsonPropertyName("ProductType")]
    public int ProductType { get; init; }

    /// <summary>Gets a value indicating whether the product is a wildcard certificate; the API spells the member <c>isWlidcard</c>.</summary>
    [JsonPropertyName("isWlidcard")]
    public bool IsWildcard { get; init; }

    /// <summary>Gets a value indicating whether the product takes subject alternative names.</summary>
    [JsonPropertyName("IsSanEnable")]
    public bool IsSanEnabled { get; init; }

    /// <summary>Gets the price rows, or <see langword="null"/> when the answer has none.</summary>
    [JsonPropertyName("PricingInfo")]
    public List<TheSslStorePricingWire>? PricingInfo { get; init; }
}
