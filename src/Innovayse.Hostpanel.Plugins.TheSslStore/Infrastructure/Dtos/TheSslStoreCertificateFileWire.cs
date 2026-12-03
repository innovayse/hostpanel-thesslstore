using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// One file of a download (the vendor's <c>Certificate</c> model).
/// </summary>
internal sealed class TheSslStoreCertificateFileWire
{
    /// <summary>Gets the file name; not relied on.</summary>
    [JsonPropertyName("FileName")]
    public string? FileName { get; init; }

    /// <summary>Gets the file text.</summary>
    [JsonPropertyName("FileContent")]
    public string? FileContent { get; init; }
}
