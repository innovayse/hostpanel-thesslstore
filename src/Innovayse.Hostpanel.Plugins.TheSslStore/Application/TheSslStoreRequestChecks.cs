using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application;

/// <summary>
/// The checks an order or a reissue passes before anything is sent. They refuse what the plugin must never send or the
/// vendor cannot take, so a refusal costs nothing at the vendor.
/// </summary>
internal static class TheSslStoreRequestChecks
{
    /// <summary>The marker every PEM private key block carries in its header, whatever its algorithm or encryption.</summary>
    private const string PrivateKeyMarker = "PRIVATE KEY";

    /// <summary>
    /// Checks a CSR and a validation choice.
    /// </summary>
    /// <param name="csrPem">The CSR in PEM form.</param>
    /// <param name="commonName">The common name of the CSR, whose approver the vendor is sent (the vendor takes one approver per order).</param>
    /// <param name="dcv">The validation the client chose.</param>
    /// <returns>
    /// <see langword="null"/> when the request may be sent; <see cref="PanelRefusalReason.CsrInvalid"/> for an empty CSR or one
    /// that carries a private key, which is never sent anywhere; <see cref="PanelRefusalReason.DcvMethodNotAllowed"/> for
    /// e-mail validation without an approver address for the common name (neither a per name entry nor the order wide one), and for any method other than e-mail, HTTP and CNAME, such as
    /// <see cref="CertificateDcvMethod.DnsTxt"/>, which no vendor source shows the order and reissue requests can ask for.
    /// </returns>
    public static PanelRefusalReason? Check(string csrPem, string commonName, CertificateDcvChoice dcv)
    {
        if (string.IsNullOrWhiteSpace(csrPem) || csrPem.Contains(PrivateKeyMarker, StringComparison.OrdinalIgnoreCase))
        {
            return PanelRefusalReason.CsrInvalid;
        }

        // The approver actually sent is the one chosen for the common name, so that is the one that must exist; testing only the
        // order wide address would refuse a client who chose a per name approver and left the general one empty.
        if (dcv.Method == CertificateDcvMethod.Email && string.IsNullOrWhiteSpace(dcv.ApproverEmailFor(commonName ?? string.Empty)))
        {
            return PanelRefusalReason.DcvMethodNotAllowed;
        }

        return dcv.Method is CertificateDcvMethod.Email or CertificateDcvMethod.Http or CertificateDcvMethod.Cname
            ? null
            : PanelRefusalReason.DcvMethodNotAllowed;
    }

    /// <summary>
    /// Tells whether a text holds a private key block.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool HoldsPrivateKey(string text)
    {
        return text.Contains(PrivateKeyMarker, StringComparison.OrdinalIgnoreCase);
    }
}
