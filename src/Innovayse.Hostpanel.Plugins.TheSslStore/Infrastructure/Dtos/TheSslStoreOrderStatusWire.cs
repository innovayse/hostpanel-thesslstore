using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The <c>OrderStatus</c> member of an order (the vendor's <c>ApiOrderStatus</c> model).
/// </summary>
internal sealed class TheSslStoreOrderStatusWire
{
    /// <summary>Gets the status word.</summary>
    [JsonPropertyName("MajorStatus")]
    public string? MajorStatus { get; init; }

    /// <summary>Gets the detail word; not read by the plugin.</summary>
    [JsonPropertyName("MinorStatus")]
    public string? MinorStatus { get; init; }
}
