using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure;

/// <summary>
/// Maps between the Wire classes and the Domain and SDK types, so no Wire class leaves Infrastructure.
/// </summary>
internal static class TheSslStoreWireMapper
{
    /// <summary>The number of server licences of every order.</summary>
    private const int ServerCount = 1;

    /// <summary>The separator between the first and the last name of a contact.</summary>
    private const char NameSeparator = ' ';

    /// <summary>
    /// Maps a product.
    /// </summary>
    /// <param name="wire">The product as the query answered it.</param>
    /// <param name="productType">The filter that listed it.</param>
    /// <returns>The product.</returns>
    public static TheSslStoreProduct ToProduct(TheSslStoreProductWire wire, int productType)
    {
        var prices = (wire.PricingInfo ?? [])
            .Select(price => new TheSslStorePrice(price.NumberOfMonths, price.Price))
            .ToList();
        return new TheSslStoreProduct(wire.ProductCode ?? string.Empty, wire.ProductName ?? string.Empty, productType, wire.IsWildcard, wire.IsSanEnabled, prices);
    }

    /// <summary>
    /// Maps an order.
    /// </summary>
    /// <param name="wire">The order as the API answered it.</param>
    /// <returns>The order.</returns>
    public static TheSslStoreOrder ToOrder(TheSslStoreOrderWire wire)
    {
        return new TheSslStoreOrder(
            wire.TheSslStoreOrderId,
            wire.CustomOrderId,
            wire.OrderStatus?.MajorStatus,
            wire.CommonName,
            wire.DnsNames,
            wire.ApproverEmail,
            wire.AuthFileName,
            wire.AuthFileContent,
            wire.CnameAuthName,
            wire.CnameAuthValue);
    }

    /// <summary>
    /// Maps the refund members of an answer.
    /// </summary>
    /// <param name="wire">The answer.</param>
    /// <returns>The refund request.</returns>
    public static TheSslStoreRefund ToRefund(TheSslStoreOrderWire wire)
    {
        var id = wire.RefundRequestId?.Trim();
        return new TheSslStoreRefund(string.IsNullOrEmpty(id) ? null : id, wire.IsRefundApproved);
    }

    /// <summary>
    /// Builds the body of a new order.
    /// </summary>
    /// <param name="auth">The credentials member.</param>
    /// <param name="order">The order.</param>
    /// <param name="renewalOf">The vendor's id of the order a renewal renews, or <see langword="null"/>.</param>
    /// <returns>The body; it holds the credentials and the CSR.</returns>
    /// <remarks>
    /// The vendor's model takes one approver address for the whole order, so e-mail validation sends the approver chosen for
    /// the common name (<see cref="CertificateDcvChoice.ApproverEmailFor"/>); a per-SAN approver for another name is not sent.
    /// </remarks>
    public static TheSslStoreNewOrderWire ToNewOrder(TheSslStoreAuthRequestWire auth, CertificateOrderContext order, string? renewalOf)
    {
        var organization = order.Organization;
        var contact = organization is null ? null : ToContact(organization);
        return new TheSslStoreNewOrderWire
        {
            AuthRequest = auth,
            ProductCode = order.ProductId,
            CustomOrderId = order.ServiceReference,
            ValidityPeriod = order.TermMonths,
            ServerCount = ServerCount,
            Csr = order.CsrPem,
            DomainName = order.CommonName,
            WebServerType = TheSslStoreUnverifiedWire.WebServerType,
            DnsNames = order.Sans.Count == 0 ? null : string.Join(TheSslStoreUnverifiedRules.DnsNamesSeparator, order.Sans),
            IsRenewalOrder = renewalOf is not null,
            RelatedOrderId = renewalOf,
            ApproverEmail = order.Dcv.Method == CertificateDcvMethod.Email ? order.Dcv.ApproverEmailFor(order.CommonName) : null,
            FileAuthDvIndicator = order.Dcv.Method == CertificateDcvMethod.Http,
            CnameAuthDvIndicator = order.Dcv.Method == CertificateDcvMethod.Cname,
            OrganisationInfo = organization is null ? null : ToOrganization(organization),
            AdminContact = contact,
            TechnicalContact = contact,
        };
    }

    /// <summary>
    /// Builds the body of a reissue.
    /// </summary>
    /// <param name="auth">The credentials member.</param>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="reissue">The new CSR, names and validation.</param>
    /// <param name="isWildcard">Whether the order is for a wildcard name.</param>
    /// <returns>The body; it holds the credentials and the CSR.</returns>
    /// <remarks>
    /// The vendor's model takes one approver address for the whole reissue, so e-mail validation sends the approver chosen
    /// for the common name (<see cref="CertificateDcvChoice.ApproverEmailFor"/>).
    /// </remarks>
    public static TheSslStoreReissueWire ToReissue(TheSslStoreAuthRequestWire auth, string orderId, CertificateReissueContext reissue, bool isWildcard)
    {
        return new TheSslStoreReissueWire
        {
            AuthRequest = auth,
            TheSslStoreOrderId = orderId,
            Csr = reissue.CsrPem,
            WebServerType = TheSslStoreUnverifiedWire.WebServerType,
            DnsNames = reissue.Sans.ToList(),
            IsWildcard = isWildcard,
            ReissueEmail = reissue.Dcv.Method == CertificateDcvMethod.Email ? reissue.Dcv.ApproverEmailFor(reissue.CommonName) : null,
            FileAuthDvIndicator = reissue.Dcv.Method == CertificateDcvMethod.Http,
            CnameAuthDvIndicator = reissue.Dcv.Method == CertificateDcvMethod.Cname,
        };
    }

    /// <summary>
    /// Maps the organization of an order.
    /// </summary>
    /// <param name="organization">The organization the host collected.</param>
    /// <returns>The organization member.</returns>
    private static TheSslStoreOrganizationInfoWire ToOrganization(CertificateOrganizationContact organization)
    {
        return new TheSslStoreOrganizationInfoWire
        {
            OrganizationName = organization.OrganizationName,
            OrganizationAddress = new TheSslStoreOrganizationAddressWire
            {
                AddressLine1 = organization.AddressLine,
                City = organization.City,
                Region = organization.Region,
                PostalCode = organization.PostalCode,
                Country = organization.CountryCode,
                Phone = organization.Phone,
            },
        };
    }

    /// <summary>
    /// Maps the contact of an organization. The given and the family name are sent as the first and the last name when the
    /// host collected both; otherwise the one contact name is split at its first space, and a name without a space is sent as
    /// both.
    /// </summary>
    /// <param name="organization">The organization the host collected.</param>
    /// <returns>The contact member.</returns>
    private static TheSslStoreContactWire ToContact(CertificateOrganizationContact organization)
    {
        var (firstName, lastName) = ContactNames(organization);
        return new TheSslStoreContactWire
        {
            FirstName = firstName,
            LastName = lastName,
            Phone = organization.ContactPhone,
            Email = organization.ContactEmail,
            OrganizationName = organization.OrganizationName,
            AddressLine1 = organization.AddressLine,
            City = organization.City,
            Region = organization.Region,
            PostalCode = organization.PostalCode,
            Country = organization.CountryCode,
        };
    }

    /// <summary>
    /// Chooses the first and the last name of the contact: the given and the family name when both are set, otherwise the
    /// contact name split at its first space.
    /// </summary>
    /// <param name="organization">The organization the host collected.</param>
    /// <returns>The first and the last name.</returns>
    private static (string FirstName, string LastName) ContactNames(CertificateOrganizationContact organization)
    {
        if (!string.IsNullOrWhiteSpace(organization.GivenName) && !string.IsNullOrWhiteSpace(organization.FamilyName))
        {
            return (organization.GivenName.Trim(), organization.FamilyName.Trim());
        }

        var name = organization.ContactName.Trim();
        var split = name.IndexOf(NameSeparator);
        return split > 0 ? (name[..split], name[(split + 1)..].Trim()) : (name, name);
    }
}
