namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// The keys of the plugin settings, exactly as <c>plugin.json</c> declares them. A key is never renamed in a release.
/// </summary>
public static class TheSslStoreConfigKeys
{
    /// <summary>The environment every call goes to: <c>sandbox</c> (the default) or <c>live</c>.</summary>
    public const string Mode = "mode";

    /// <summary>The ISO 4217 code of the catalogue prices, three upper case letters; <c>USD</c> when empty.</summary>
    public const string Currency = "currency";
}
