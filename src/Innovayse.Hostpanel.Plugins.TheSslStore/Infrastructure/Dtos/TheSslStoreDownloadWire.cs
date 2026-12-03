using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

/// <summary>
/// The answer of a download (the vendor's <c>DownloadCertificateResponse</c> model).
/// </summary>
internal sealed class TheSslStoreDownloadWire : TheSslStoreAnswerWire
{
    /// <summary>Gets the files, or <see langword="null"/> when the answer has none.</summary>
    [JsonPropertyName("Certificates")]
    public List<TheSslStoreCertificateFileWire>? Certificates { get; init; }
}
