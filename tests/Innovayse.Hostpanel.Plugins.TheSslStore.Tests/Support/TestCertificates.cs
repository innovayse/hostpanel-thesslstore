using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

/// <summary>
/// Generates a synthetic certificate chain in the test run, so no real certificate is a fixture. Keys are P-256 and are
/// thrown away with the certificates; only public material leaves this class, plus a private key block on request so a
/// test can prove the plugin never answers one.
/// </summary>
internal static class TestCertificates
{
    /// <summary>The serial number of the leaf, as bytes.</summary>
    private static readonly byte[] LeafSerialBytes = [0x0A, 0x1B, 0x2C, 0x3D];

    /// <summary>The serial number of the intermediate, as bytes.</summary>
    private static readonly byte[] IntermediateSerialBytes = [0x01, 0x02];

    /// <summary>
    /// Generates a chain whose leaf is valid from one day after <paramref name="now"/> for ninety days.
    /// </summary>
    /// <param name="now">The moment the authorities start being valid.</param>
    /// <returns>The chain.</returns>
    public static TestChain Create(DateTimeOffset now)
    {
        using var rootKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var rootRequest = new CertificateRequest("CN=Sample Test Root", rootKey, HashAlgorithmName.SHA256);
        rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var root = rootRequest.CreateSelfSigned(now, now.AddYears(5));

        using var intermediateKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var intermediateRequest = new CertificateRequest("CN=Sample Test Intermediate", intermediateKey, HashAlgorithmName.SHA256);
        intermediateRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        using var intermediatePublic = intermediateRequest.Create(root, now, now.AddYears(4), IntermediateSerialBytes);
        using var intermediate = intermediatePublic.CopyWithPrivateKey(intermediateKey);

        using var leafKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var leafRequest = new CertificateRequest("CN=www.example.test", leafKey, HashAlgorithmName.SHA256);
        leafRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        var notBefore = now.AddDays(1);
        var notAfter = now.AddDays(91);
        using var leaf = leafRequest.Create(intermediate, notBefore, notAfter, LeafSerialBytes);

        return new TestChain(
            leaf.ExportCertificatePem(),
            intermediate.ExportCertificatePem(),
            root.ExportCertificatePem(),
            leaf.SerialNumber,
            new DateTimeOffset(leaf.NotBefore.ToUniversalTime(), TimeSpan.Zero),
            new DateTimeOffset(leaf.NotAfter.ToUniversalTime(), TimeSpan.Zero));
    }

    /// <summary>
    /// Generates a throw-away private key block, so a test can put one in a download and prove it is never answered.
    /// </summary>
    /// <returns>A PEM <c>PRIVATE KEY</c> block.</returns>
    public static string PrivateKeyPem()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return key.ExportPkcs8PrivateKeyPem();
    }
}
