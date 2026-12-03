using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The base of every answer the plugin reads: the answers carry the API's verdict in their <c>AuthResponse</c> member.
/// </summary>
internal abstract class TheSslStoreAnswerWire
{
    /// <summary>Gets the verdict, or <see langword="null"/> when the answer has none.</summary>
    [JsonPropertyName("AuthResponse")]
    public TheSslStoreAuthResponseWire? AuthResponse { get; init; }
}
