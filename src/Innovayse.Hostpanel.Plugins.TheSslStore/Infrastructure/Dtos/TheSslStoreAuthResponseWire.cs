using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The <c>AuthResponse</c> member of every answer (the vendor's <c>AuthResponse</c> model). Only <c>isError</c> is read: the <c>Message</c> sentences are the vendor's text, which the plugin never reads, returns or logs, so they are not mapped at all.
/// </summary>
internal sealed class TheSslStoreAuthResponseWire
{
    /// <summary>Gets a value indicating whether the API refused the call.</summary>
    [JsonPropertyName("isError")]
    public bool IsError { get; init; }
}
