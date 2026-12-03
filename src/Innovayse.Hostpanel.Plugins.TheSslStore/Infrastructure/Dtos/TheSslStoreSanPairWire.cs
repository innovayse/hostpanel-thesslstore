using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// One change of a subject alternative name in a reissue (the vendor's <c>Pair</c> model).
/// </summary>
internal sealed class TheSslStoreSanPairWire
{
    /// <summary>Gets the name before the change; empty for an added name.</summary>
    [JsonPropertyName("OldValue")]
    public string OldValue { get; init; } = string.Empty;

    /// <summary>Gets the name after the change; empty for a removed name.</summary>
    [JsonPropertyName("NewValue")]
    public string NewValue { get; init; } = string.Empty;
}
