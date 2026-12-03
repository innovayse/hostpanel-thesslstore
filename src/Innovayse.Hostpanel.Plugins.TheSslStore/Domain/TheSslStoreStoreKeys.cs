using System.Security.Cryptography;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// The keys the plugin writes to its plugin store. A store key allows only letters, digits, <c>.</c>, <c>-</c>, <c>_</c> and
/// <c>:</c> and at most 200 characters, while a service reference and a vendor order id are opaque text, so each key is a
/// fixed prefix and the SHA-256 of the value in lower case hexadecimal: always valid, always the same for the same value,
/// and never the value itself.
/// </summary>
public static class TheSslStoreStoreKeys
{
    /// <summary>The prefix of the entry of a service reference.</summary>
    private const string ServicePrefix = "service:";

    /// <summary>The prefix of the mark of an order id the plugin placed.</summary>
    private const string OrderPrefix = "order:";

    /// <summary>The prefix of the refund request of an order.</summary>
    private const string RefundPrefix = "refund:";

    /// <summary>The prefix of the revocation request of an order.</summary>
    private const string RevokePrefix = "revoke:";

    /// <summary>
    /// Builds the key of the entry of a service reference.
    /// </summary>
    /// <param name="serviceReference">The host's service reference.</param>
    /// <returns>The key.</returns>
    public static string Service(string serviceReference)
    {
        return ServicePrefix + Hash(serviceReference);
    }

    /// <summary>
    /// Builds the key of the mark that the plugin placed an order.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <returns>The key.</returns>
    public static string Order(string orderId)
    {
        return OrderPrefix + Hash(orderId);
    }

    /// <summary>
    /// Builds the key of the refund request of an order.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <returns>The key.</returns>
    public static string Refund(string orderId)
    {
        return RefundPrefix + Hash(orderId);
    }

    /// <summary>
    /// Builds the key of the revocation request of an order.
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <returns>The key.</returns>
    public static string Revoke(string orderId)
    {
        return RevokePrefix + Hash(orderId);
    }

    /// <summary>
    /// Hashes a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The SHA-256 of its UTF-8 bytes, 64 lower case hexadecimal digits.</returns>
    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }
}
