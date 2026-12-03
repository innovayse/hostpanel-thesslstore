using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// Reads the <c>mode</c> setting. An empty setting is the sandbox, so a plugin nobody configured cannot buy a real
/// certificate. Any word other than the two below is not a mode, and the plugin then sends nothing at all.
/// </summary>
public static class TheSslStoreModes
{
    /// <summary>The setting word of <see cref="TheSslStoreMode.Sandbox"/>.</summary>
    public const string Sandbox = "sandbox";

    /// <summary>The setting word of <see cref="TheSslStoreMode.Live"/>.</summary>
    public const string Live = "live";

    /// <summary>
    /// Reads a saved setting by its exact word.
    /// </summary>
    /// <param name="setting">The saved text, or <see langword="null"/> when the operator saved none.</param>
    /// <returns>The mode, or <see langword="null"/> when the text is neither word.</returns>
    public static TheSslStoreMode? Parse(string? setting)
    {
        var word = setting?.Trim();
        if (string.IsNullOrEmpty(word))
        {
            return TheSslStoreMode.Sandbox;
        }

        return word switch
        {
            Sandbox => TheSslStoreMode.Sandbox,
            Live => TheSslStoreMode.Live,
            _ => null,
        };
    }
}
