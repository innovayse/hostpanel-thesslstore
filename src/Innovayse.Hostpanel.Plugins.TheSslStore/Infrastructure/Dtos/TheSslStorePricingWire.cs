using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// One row of <c>PricingInfo</c> of a product (the vendor's <c>ProductPricing</c> model).
/// </summary>
internal sealed class TheSslStorePricingWire
{
    /// <summary>Gets the term in months.</summary>
    [JsonPropertyName("NumberOfMonths")]
    public int NumberOfMonths { get; init; }

    /// <summary>Gets the partner's price of the term.</summary>
    [JsonPropertyName("Price")]
    public decimal Price { get; init; }
}
