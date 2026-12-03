namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

/// <summary>
/// The TheSSLStore environment every call of the plugin goes to, chosen by the <c>mode</c> setting. The values start at 1 and
/// are never renumbered.
/// </summary>
public enum TheSslStoreMode
{
    /// <summary>The sandbox environment: orders are test orders and buy nothing. The default, so a half configured plugin cannot buy.</summary>
    Sandbox = 1,

    /// <summary>The live environment: orders buy real certificates and spend the partner balance.</summary>
    Live = 2,
}
