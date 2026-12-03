using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// Reads the <c>currency</c> setting. The partner API reports prices as bare numbers and does not name their currency, so
/// the operator states it once for the partner account.
/// </summary>
public static partial class TheSslStoreCurrencies
{
    /// <summary>The currency an empty setting stands for.</summary>
    public const string Default = "USD";

    /// <summary>
    /// Reads a saved setting.
    /// </summary>
    /// <param name="setting">The saved text, or <see langword="null"/> when the operator saved none.</param>
    /// <returns>The ISO 4217 code, <see cref="Default"/> for an empty setting, or <see langword="null"/> when the text is not three upper case letters.</returns>
    public static string? Parse(string? setting)
    {
        var code = setting?.Trim();
        if (string.IsNullOrEmpty(code))
        {
            return Default;
        }

        return CodePattern().IsMatch(code) ? code : null;
    }

    /// <summary>Three upper case ASCII letters.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[A-Z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();
}
