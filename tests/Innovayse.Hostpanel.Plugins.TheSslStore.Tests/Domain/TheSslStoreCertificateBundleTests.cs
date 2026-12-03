using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Domain;

/// <summary>
/// The certificate bundle: the leaf and the chain are found by their contents in any file order, a root is left out of the
/// chain, a private key block is never read, and files without a single leaf give no certificate.
/// </summary>
public sealed class TheSslStoreCertificateBundleTests
{
    /// <summary>The moment the generated chain starts.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Files in any order, one of them holding the whole chain, give the leaf and the intermediate.
    /// </summary>
    [Fact]
    public void Build_ChainInOneFile_FindsTheLeafAndTheIntermediate()
    {
        var chain = TestCertificates.Create(Now);

        var certificate = TheSslStoreCertificateBundle.Build([chain.RootPem + chain.IntermediatePem + chain.LeafPem]);

        Assert.NotNull(certificate);
        Assert.Equal(chain.LeafPem.Trim(), certificate.CertificatePem.Trim());
        Assert.Equal(chain.IntermediatePem.Trim(), certificate.ChainPem.Trim());
        Assert.Equal(chain.LeafSerial, certificate.SerialNumber);
    }

    /// <summary>
    /// A private key block next to the leaf is not part of the answer.
    /// </summary>
    [Fact]
    public void Build_PrivateKeyInAFile_IsNeverAnswered()
    {
        var chain = TestCertificates.Create(Now);

        var certificate = TheSslStoreCertificateBundle.Build([TestCertificates.PrivateKeyPem() + chain.LeafPem, chain.IntermediatePem]);

        Assert.NotNull(certificate);
        Assert.DoesNotContain("PRIVATE KEY", certificate.CertificatePem + certificate.ChainPem, StringComparison.Ordinal);
    }

    /// <summary>
    /// Files with no certificate, or with only authorities, give no certificate.
    /// </summary>
    [Fact]
    public void Build_NoLeaf_IsNull()
    {
        var chain = TestCertificates.Create(Now);

        Assert.Null(TheSslStoreCertificateBundle.Build(["not a certificate"]));
        Assert.Null(TheSslStoreCertificateBundle.Build([chain.RootPem, chain.IntermediatePem]));
    }
}
