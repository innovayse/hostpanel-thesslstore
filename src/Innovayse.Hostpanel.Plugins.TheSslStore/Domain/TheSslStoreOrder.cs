namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// An order as the partner API answers it (the vendor's <c>OrderResponse</c> model), with the members the plugin reads. The
/// approver address is personal data and the validation members are instructions for the client, so <see cref="ToString"/>
/// prints the order id and the status word only.
/// </summary>
/// <param name="OrderId">The vendor's order id (<c>TheSSLStoreOrderID</c>), or <see langword="null"/> when the answer has none yet.</param>
/// <param name="CustomOrderId">The reseller's own reference the order was placed under (<c>CustomOrderID</c>), or <see langword="null"/>.</param>
/// <param name="MajorStatus">The status word (<c>OrderStatus.MajorStatus</c>), read by <see cref="TheSslStoreStatusWords"/>.</param>
/// <param name="CommonName">The common name of the certificate (<c>CommonName</c>), or <see langword="null"/>.</param>
/// <param name="DnsNames">The other names of the certificate as one text (<c>DNSNames</c>), or <see langword="null"/>.</param>
/// <param name="ApproverEmail">The approver address of e-mail validation (<c>ApproverEmail</c>), or <see langword="null"/>.</param>
/// <param name="AuthFileName">The file name of HTTP validation (<c>AuthFileName</c>), or <see langword="null"/>.</param>
/// <param name="AuthFileContent">The file content of HTTP validation (<c>AuthFileContent</c>), or <see langword="null"/>.</param>
/// <param name="CnameHost">The CNAME record name of DNS validation, read from an unverified member, or <see langword="null"/>.</param>
/// <param name="CnameTarget">The CNAME record target of DNS validation, read from an unverified member, or <see langword="null"/>.</param>
public sealed record TheSslStoreOrder(
    string? OrderId,
    string? CustomOrderId,
    string? MajorStatus,
    string? CommonName,
    string? DnsNames,
    string? ApproverEmail,
    string? AuthFileName,
    string? AuthFileContent,
    string? CnameHost,
    string? CnameTarget)
{
    /// <summary>
    /// Describes the order without its personal data or validation values.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"TheSslStoreOrder {{ OrderId = {OrderId}, MajorStatus = {MajorStatus} }}";
    }
}
