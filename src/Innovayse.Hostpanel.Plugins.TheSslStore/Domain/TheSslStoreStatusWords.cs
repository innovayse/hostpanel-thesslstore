using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// Reads the <c>OrderStatus.MajorStatus</c> word of an order. The words are the ones the vendor's own white label store
/// sorts its orders by (TheSSLStore-Reseller/TheSSLStore-White-Label, the order status helpers), compared without regard to
/// case as that code does. A word is read by its exact text, never parsed as an enum. A word that is not listed here is not
/// guessed at: it reads as <see langword="null"/>, which the plugin reports as <see cref="CertificateStatus.Pending"/>, so an
/// unknown word can never become <see cref="CertificateStatus.Issued"/>.
/// </summary>
public static class TheSslStoreStatusWords
{
    /// <summary>The order waits for validation or processing.</summary>
    public const string Pending = "pending";

    /// <summary>The certificate is issued and in force.</summary>
    public const string Active = "active";

    /// <summary>The certificate is issued.</summary>
    public const string Issued = "issued";

    /// <summary>The certificate is issued and valid.</summary>
    public const string Valid = "valid";

    /// <summary>The certificate was reissued and the new one is in force.</summary>
    public const string Reissued = "reissued";

    /// <summary>The order is complete.</summary>
    public const string Complete = "complete";

    /// <summary>The order is completed.</summary>
    public const string Completed = "completed";

    /// <summary>The order was cancelled.</summary>
    public const string Cancelled = "cancelled";

    /// <summary>The order was refunded.</summary>
    public const string Refunded = "refunded";

    /// <summary>The order was rejected.</summary>
    public const string Rejected = "rejected";

    /// <summary>The order was rejected, in the two word form.</summary>
    public const string OrderRejected = "order rejected";

    /// <summary>The certificate authority failed to generate the certificate.</summary>
    public const string GenerationFailed = "certgen_failed";

    /// <summary>The certificate was revoked.</summary>
    public const string Revoked = "revoked";

    /// <summary>The certificate is past its validity.</summary>
    public const string Expired = "expired";

    /// <summary>
    /// Reads a major status word.
    /// </summary>
    /// <param name="majorStatus">The word as the API answered it, or <see langword="null"/>.</param>
    /// <returns>The status, or <see langword="null"/> for an empty or unknown word.</returns>
    public static CertificateStatus? Read(string? majorStatus)
    {
        var word = majorStatus?.Trim().ToLowerInvariant();
        return word switch
        {
            Pending => CertificateStatus.Validating,
            Active or Issued or Valid or Reissued or Complete or Completed => CertificateStatus.Issued,
            Cancelled or Refunded => CertificateStatus.Cancelled,
            Rejected or OrderRejected or GenerationFailed => CertificateStatus.Rejected,
            Revoked => CertificateStatus.Revoked,
            Expired => CertificateStatus.Expired,
            _ => null,
        };
    }
}
