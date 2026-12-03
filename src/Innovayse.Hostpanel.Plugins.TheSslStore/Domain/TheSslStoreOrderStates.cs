using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// Turns an order the API answered into the host's <see cref="CertificateOrderState"/>: its status from the status word,
/// never <see cref="CertificateStatus.Issued"/> unless the word says so, and the validation steps from the validation
/// members the order carries. The order does not say which method the client chose, so the steps follow the members that
/// are filled: a validation file means HTTP, a CNAME record means DNS, and otherwise an approver address means e-mail.
/// </summary>
public static class TheSslStoreOrderStates
{
    /// <summary>The scheme the validation file is fetched over.</summary>
    private const string HttpScheme = "http://";

    /// <summary>The label prefix of a wildcard name, removed because the file is served on the base name.</summary>
    private const string WildcardPrefix = "*.";

    /// <summary>
    /// Builds the state of an order.
    /// </summary>
    /// <param name="provisioningRef">The reference the host keeps: the vendor's order id.</param>
    /// <param name="order">The order as the API answered it.</param>
    /// <returns>The state.</returns>
    public static CertificateOrderState Build(string provisioningRef, TheSslStoreOrder order)
    {
        var status = TheSslStoreStatusWords.Read(order.MajorStatus) ?? CertificateStatus.Pending;
        return new CertificateOrderState(provisioningRef, status, Steps(order, StepStatusOf(status)));
    }

    /// <summary>
    /// Builds the state of an order whose answer the plugin has not read yet: waiting, with no steps.
    /// </summary>
    /// <param name="provisioningRef">The vendor's order id.</param>
    /// <returns>The state.</returns>
    public static CertificateOrderState Waiting(string provisioningRef)
    {
        return new CertificateOrderState(provisioningRef, CertificateStatus.Pending, []);
    }

    /// <summary>
    /// Lists the names of an order: its common name, then its other names, each once, in lower case.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <returns>The names; empty when the order answers none.</returns>
    public static IReadOnlyList<string> NamesOf(TheSslStoreOrder order)
    {
        var names = new List<string>();
        if (!string.IsNullOrWhiteSpace(order.CommonName))
        {
            names.Add(order.CommonName.Trim().ToLowerInvariant());
        }

        if (!string.IsNullOrWhiteSpace(order.DnsNames))
        {
            names.AddRange(order.DnsNames
                .Split(TheSslStoreUnverifiedRules.DnsNamesSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(name => name.ToLowerInvariant()));
        }

        return names.Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// Gives the status of every step from the status of the order.
    /// </summary>
    /// <param name="status">The status of the order.</param>
    /// <returns>Passed once the certificate was issued, failed for a rejected order, pending otherwise.</returns>
    private static CertificateValidationStepStatus StepStatusOf(CertificateStatus status)
    {
        return status switch
        {
            CertificateStatus.Issued or CertificateStatus.Revoked or CertificateStatus.Expired => CertificateValidationStepStatus.Passed,
            CertificateStatus.Rejected => CertificateValidationStepStatus.Failed,
            _ => CertificateValidationStepStatus.Pending,
        };
    }

    /// <summary>
    /// Builds the validation steps of an order from the validation members it carries.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <param name="status">The status every step has.</param>
    /// <returns>The steps; empty when the order carries no validation member.</returns>
    private static IReadOnlyList<CertificateValidationStep> Steps(TheSslStoreOrder order, CertificateValidationStepStatus status)
    {
        var names = NamesOf(order);
        if (!string.IsNullOrWhiteSpace(order.AuthFileName) && !string.IsNullOrWhiteSpace(order.AuthFileContent))
        {
            var file = order.AuthFileName.Trim();
            return names
                .Select(name => name.StartsWith(WildcardPrefix, StringComparison.Ordinal) ? name[WildcardPrefix.Length..] : name)
                .Distinct(StringComparer.Ordinal)
                .Select(name => new CertificateValidationStep(name, CertificateDcvMethod.Http, status)
                {
                    HttpUrl = HttpScheme + name + TheSslStoreUnverifiedRules.HttpValidationFolder + file,
                    HttpContent = order.AuthFileContent,
                })
                .ToList();
        }

        var commonName = names.Count > 0 ? names[0] : null;
        if (!string.IsNullOrWhiteSpace(order.CnameHost) && !string.IsNullOrWhiteSpace(order.CnameTarget))
        {
            return [new CertificateValidationStep(commonName, CertificateDcvMethod.Cname, status) { CnameHost = order.CnameHost.Trim(), CnameTarget = order.CnameTarget.Trim() }];
        }

        if (!string.IsNullOrWhiteSpace(order.ApproverEmail))
        {
            return [new CertificateValidationStep(commonName, CertificateDcvMethod.Email, status) { ApproverEmail = order.ApproverEmail.Trim() }];
        }

        return [];
    }
}
