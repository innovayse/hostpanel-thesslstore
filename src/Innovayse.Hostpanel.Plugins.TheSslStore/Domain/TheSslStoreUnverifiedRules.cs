namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// The domain rules this plugin could not confirm from a source owned by TheSSLStore. Each one is listed in the README under
/// "Assumptions to verify against the sandbox" and must be checked there before the plugin is used live. They are kept in
/// this one class so a reviewer finds every guess in one place and none hides in the code.
/// </summary>
public static class TheSslStoreUnverifiedRules
{
    /// <summary>
    /// The most subject alternative names a SAN enabled product takes besides the common name. The product query answers no
    /// maximum; 24 is the number the vendor's white label store writes for every product, which is not a per product limit
    /// the API states.
    /// </summary>
    public const int SanEnabledMaxSans = 24;

    /// <summary>
    /// The folder below which the file of HTTP validation is served. The order answers only the file name
    /// (<c>AuthFileName</c>); this is the folder the CA/Browser Forum requirements name, assumed to be the one the vendor
    /// checks.
    /// </summary>
    public const string HttpValidationFolder = "/.well-known/pki-validation/";

    /// <summary>
    /// The separator of the <c>DNSNames</c> text of a new order and of an order answer. The vendor's request model types the
    /// member as one string; the separator is not stated.
    /// </summary>
    public const char DnsNamesSeparator = ',';
}
