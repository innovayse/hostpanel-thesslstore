using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Hostpanel.Sdk.Plugins.Certificates;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// Builds the issued certificate from the files of a download (<c>Certificates[].FileContent</c>). The file names are not
/// relied on: every PEM <c>CERTIFICATE</c> block of every file is parsed, the leaf is the one certificate that is not a
/// certificate authority and issued none of the others, and the chain follows the issuer of each certificate upwards,
/// without a self signed root. Only <c>CERTIFICATE</c> blocks are read, so a private key block a file might hold is never
/// read, kept or answered.
/// </summary>
public static partial class TheSslStoreCertificateBundle
{
    /// <summary>The separator between two PEM blocks of the chain.</summary>
    private const string BlockSeparator = "\n";

    /// <summary>
    /// Builds the certificate.
    /// </summary>
    /// <param name="fileContents">The text of every file of the download.</param>
    /// <returns>The certificate, or <see langword="null"/> when the files hold no single leaf certificate.</returns>
    public static IssuedCertificate? Build(IEnumerable<string> fileContents)
    {
        var certificates = Parse(fileContents);
        try
        {
            var leaves = certificates.Where(candidate => !IsAuthority(candidate) && !certificates.Any(other => !ReferenceEquals(other, candidate) && IssuedBy(other, candidate))).ToList();
            if (leaves.Count != 1)
            {
                return null;
            }

            var leaf = leaves[0];
            var chain = ChainOf(leaf, certificates);
            return new IssuedCertificate(
                leaf.ExportCertificatePem(),
                string.Join(BlockSeparator, chain.Select(certificate => certificate.ExportCertificatePem())),
                leaf.SerialNumber.ToUpperInvariant(),
                new DateTimeOffset(leaf.NotBefore.ToUniversalTime(), TimeSpan.Zero),
                new DateTimeOffset(leaf.NotAfter.ToUniversalTime(), TimeSpan.Zero));
        }
        finally
        {
            foreach (var certificate in certificates)
            {
                certificate.Dispose();
            }
        }
    }

    /// <summary>
    /// Parses every PEM certificate block of the files, each certificate once.
    /// </summary>
    /// <param name="fileContents">The file texts.</param>
    /// <returns>The certificates; the caller disposes them.</returns>
    private static List<X509Certificate2> Parse(IEnumerable<string> fileContents)
    {
        var certificates = new List<X509Certificate2>();
        var thumbprints = new HashSet<string>(StringComparer.Ordinal);
        foreach (var content in fileContents)
        {
            foreach (Match block in CertificateBlock().Matches(content))
            {
                X509Certificate2 certificate;
                try
                {
                    certificate = X509Certificate2.CreateFromPem(block.Value);
                }
                catch (CryptographicException)
                {
                    // A block that is not a certificate is skipped: the leaf check below then decides whether enough is left.
                    continue;
                }

                if (thumbprints.Add(certificate.Thumbprint))
                {
                    certificates.Add(certificate);
                }
                else
                {
                    certificate.Dispose();
                }
            }
        }

        return certificates;
    }

    /// <summary>
    /// Follows the issuers of a leaf upwards through the certificates, stopping at a self signed root, which is not part of
    /// the chain a server sends.
    /// </summary>
    /// <param name="leaf">The leaf.</param>
    /// <param name="certificates">Every certificate of the download.</param>
    /// <returns>The intermediates, from the issuer of the leaf upwards.</returns>
    private static List<X509Certificate2> ChainOf(X509Certificate2 leaf, List<X509Certificate2> certificates)
    {
        var chain = new List<X509Certificate2>();
        var current = leaf;
        while (certificates.FirstOrDefault(candidate => !ReferenceEquals(candidate, current) && !chain.Contains(candidate) && IssuedBy(current, candidate)) is { } issuer
            && !IsSelfSigned(issuer))
        {
            chain.Add(issuer);
            current = issuer;
        }

        return chain;
    }

    /// <summary>
    /// Tells whether a certificate names another as its issuer.
    /// </summary>
    /// <param name="subject">The certificate that was issued.</param>
    /// <param name="issuer">The candidate issuer.</param>
    /// <returns><see langword="true"/> when the issuer name of <paramref name="subject"/> is the subject name of <paramref name="issuer"/>.</returns>
    private static bool IssuedBy(X509Certificate2 subject, X509Certificate2 issuer)
    {
        return subject.IssuerName.RawData.AsSpan().SequenceEqual(issuer.SubjectName.RawData);
    }

    /// <summary>
    /// Tells whether a certificate is self signed by name.
    /// </summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns><see langword="true"/> when its issuer is its subject.</returns>
    private static bool IsSelfSigned(X509Certificate2 certificate)
    {
        return IssuedBy(certificate, certificate);
    }

    /// <summary>
    /// Tells whether a certificate is a certificate authority by its basic constraints.
    /// </summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns><see langword="true"/> when it carries basic constraints that make it an authority.</returns>
    private static bool IsAuthority(X509Certificate2 certificate)
    {
        return certificate.Extensions.OfType<X509BasicConstraintsExtension>().Any(extension => extension.CertificateAuthority);
    }

    /// <summary>One PEM certificate block, headers included.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("-----BEGIN CERTIFICATE-----[A-Za-z0-9+/=\\s]+?-----END CERTIFICATE-----", RegexOptions.CultureInvariant)]
    private static partial Regex CertificateBlock();
}
