using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Domain;

/// <summary>
/// The status words: each word the vendor's own store sorts by maps to one status, without regard to case, and any other
/// word is unknown rather than guessed.
/// </summary>
public sealed class TheSslStoreStatusWordsTests
{
    /// <summary>
    /// Every known word maps to its status, in any case.
    /// </summary>
    /// <param name="word">The word as the API answers it.</param>
    /// <param name="expected">The status.</param>
    [Theory]
    [InlineData("Pending", CertificateStatus.Validating)]
    [InlineData("Active", CertificateStatus.Issued)]
    [InlineData("ISSUED", CertificateStatus.Issued)]
    [InlineData("valid", CertificateStatus.Issued)]
    [InlineData("Reissued", CertificateStatus.Issued)]
    [InlineData("Complete", CertificateStatus.Issued)]
    [InlineData("Completed", CertificateStatus.Issued)]
    [InlineData("Cancelled", CertificateStatus.Cancelled)]
    [InlineData("Refunded", CertificateStatus.Cancelled)]
    [InlineData("Rejected", CertificateStatus.Rejected)]
    [InlineData("Order Rejected", CertificateStatus.Rejected)]
    [InlineData("CERTGEN_FAILED", CertificateStatus.Rejected)]
    [InlineData("Revoked", CertificateStatus.Revoked)]
    [InlineData(" Expired ", CertificateStatus.Expired)]
    public void Read_KnownWord_MapsToItsStatus(string word, CertificateStatus expected)
    {
        Assert.Equal(expected, TheSslStoreStatusWords.Read(word));
    }

    /// <summary>
    /// An empty or unknown word, a number and a word list are unknown, so they can never read as issued.
    /// </summary>
    /// <param name="word">The word.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Enrolled")]
    [InlineData("Replaced")]
    [InlineData("3")]
    [InlineData("Active,Revoked")]
    public void Read_UnknownWord_IsNull(string? word)
    {
        Assert.Null(TheSslStoreStatusWords.Read(word));
    }
}
