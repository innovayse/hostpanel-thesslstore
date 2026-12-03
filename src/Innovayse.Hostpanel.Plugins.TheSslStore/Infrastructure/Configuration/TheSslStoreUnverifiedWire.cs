namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;

/// <summary>
/// The parts of the wire this plugin could not confirm from a source owned by TheSSLStore: the vendor's public documentation
/// could not be read, and its own repositories (TheSSLStore-Reseller on GitHub) do not show them. Each is listed in the README
/// under "Assumptions to verify against the sandbox" and must be checked there before the plugin is used live. They are kept
/// in this one class so every guess about the wire is in one place.
/// </summary>
public static class TheSslStoreUnverifiedWire
{
    /// <summary>The live host. Only the sandbox host appears in a vendor-owned source; the live one is assumed to drop the <c>sandbox-</c> prefix.</summary>
    public const string LiveHost = "api.thesslstore.com";

    /// <summary>The path of a new order. The vendor's code has the request model (<c>NewOrderRequest</c>) but never sends it.</summary>
    public const string NewOrderPath = "order/neworder/";

    /// <summary>The path of a revocation request. No vendor-owned source shows a revocation call.</summary>
    public const string RevokePath = "order/certificaterevokerequest/";

    /// <summary>The new order and reissue member that asks for HTTP file validation instead of e-mail.</summary>
    public const string FileAuthDvIndicator = "FileAuthDVIndicator";

    /// <summary>The new order and reissue member that asks for DNS CNAME validation instead of e-mail.</summary>
    public const string CnameAuthDvIndicator = "CNAMEAuthDVIndicator";

    /// <summary>The order answer member that carries the CNAME record name of DNS validation.</summary>
    public const string CnameAuthName = "CNAMEAuthName";

    /// <summary>The order answer member that carries the CNAME record target of DNS validation.</summary>
    public const string CnameAuthValue = "CNAMEAuthValue";

    /// <summary>The web server type sent with a new order and a reissue; the vendor's list of accepted values is not known.</summary>
    public const string WebServerType = "Other";
}
