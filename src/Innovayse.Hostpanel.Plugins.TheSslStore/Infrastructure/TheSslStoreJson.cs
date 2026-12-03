using System.Text.Json;
using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure;

/// <summary>
/// How the plugin reads and writes the API's JSON. Reads use the plain defaults: member names match exactly, as the Wire
/// classes pin them with <c>JsonPropertyName</c>, and a number is read from a number only, so an answer that only looks like
/// the API's is not taken for it. Writes leave out a member that is <see langword="null"/>, so an optional member the plugin
/// has no value for is not sent at all.
/// </summary>
internal static class TheSslStoreJson
{
    /// <summary>The options every read uses.</summary>
    public static readonly JsonSerializerOptions ReadOptions = new();

    /// <summary>The options every write uses.</summary>
    public static readonly JsonSerializerOptions WriteOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
}
