using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application;

/// <summary>
/// Downloads and reissues the certificate of an order. Both read the order first and act only on an order whose status word
/// says it is issued, so a certificate is never answered or reissued for an order the vendor has not issued.
/// </summary>
internal sealed class TheSslStoreCertificateOperations
{
    /// <summary>The label of the download, for the exception of a download without a leaf certificate.</summary>
    private const string DownloadOperation = "download";

    /// <summary>The prefix of a wildcard name.</summary>
    private const string WildcardPrefix = "*.";

    /// <summary>
    /// Structured logger; it receives the host's service id and never a certificate, a CSR or the vendor's text.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public TheSslStoreCertificateOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Downloads the issued certificate and its chain.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="service">The service; its provisioning reference is the vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The certificate, <c>NotFound</c>, or a refusal (<see cref="PanelRefusalReason.NotIssuedYet"/> before issuance).</returns>
    /// <exception cref="TheSslStoreApiException">The download of an issued order holds no single leaf certificate.</exception>
    public async Task<ValueResult<IssuedCertificate, PanelRefusalReason>> DownloadAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        PanelService service,
        CancellationToken ct)
    {
        if (TheSslStoreOrderReads.OrderIdOf(service.ProvisioningRef) is not { } orderId)
        {
            return ValueResult<IssuedCertificate, PanelRefusalReason>.NotFound();
        }

        var read = await TheSslStoreOrderReads.ReadAsync(api, map, orderId, ct);
        if (read.Value is not { } order)
        {
            return new ValueResult<IssuedCertificate, PanelRefusalReason>(read.Outcome, null, read.Reason);
        }

        if (TheSslStoreStatusWords.Read(order.MajorStatus) != CertificateStatus.Issued)
        {
            return ValueResult<IssuedCertificate, PanelRefusalReason>.Refused(PanelRefusalReason.NotIssuedYet);
        }

        var download = await api.DownloadAsync(orderId, ct);
        if (download.Value is not { } files)
        {
            _logger.LogWarning("TheSSLStore refused the download of service {ServiceId}.", service.ServiceId);
            return ValueResult<IssuedCertificate, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        if (files.Any(TheSslStoreRequestChecks.HoldsPrivateKey))
        {
            // Only certificate blocks are read below; the key block is dropped and its presence is worth an operator's look.
            _logger.LogWarning("TheSSLStore answered a private key block in the download of service {ServiceId}; it was ignored.", service.ServiceId);
        }

        return TheSslStoreCertificateBundle.Build(files) is { } certificate
            ? ValueResult<IssuedCertificate, PanelRefusalReason>.Done(certificate)
            : throw new TheSslStoreApiException(TheSslStoreApiFailureKind.Unexpected, DownloadOperation, "the download holds no single leaf certificate");
    }

    /// <summary>
    /// Reissues the certificate of an issued order with a new CSR and names.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="context">The order, the new CSR, the names and the validation.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order under the id the reissue answered, <c>NotFound</c>, or a refusal.</returns>
    public async Task<ValueResult<CertificateOrderState, PanelRefusalReason>> ReissueAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        CertificateReissueContext context,
        CancellationToken ct)
    {
        if (TheSslStoreOrderReads.OrderIdOf(context.Service.ProvisioningRef) is not { } orderId)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.NotFound();
        }

        if (TheSslStoreRequestChecks.Check(context.CsrPem, context.CommonName, context.Dcv) is { } refusal)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(refusal);
        }

        var read = await TheSslStoreOrderReads.ReadAsync(api, map, orderId, ct);
        if (read.Value is not { } order)
        {
            return new ValueResult<CertificateOrderState, PanelRefusalReason>(read.Outcome, null, read.Reason);
        }

        if (TheSslStoreStatusWords.Read(order.MajorStatus) != CertificateStatus.Issued)
        {
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(PanelRefusalReason.NotIssuedYet);
        }

        var isWildcard = context.CommonName.StartsWith(WildcardPrefix, StringComparison.Ordinal);
        var reissued = await api.ReissueAsync(orderId, context, isWildcard, ct);
        if (reissued.Value is not { } answer)
        {
            _logger.LogWarning("TheSSLStore refused the reissue of service {ServiceId}.", context.Service.ServiceId);
            return ValueResult<CertificateOrderState, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        var answeredId = TheSslStoreOrderReads.OrderIdOf(answer.OrderId) ?? orderId;
        if (!string.Equals(answeredId, orderId, StringComparison.Ordinal))
        {
            await map.RememberOrderAsync(answeredId, ct);
        }

        return ValueResult<CertificateOrderState, PanelRefusalReason>.Done(TheSslStoreOrderStates.Build(answeredId, answer));
    }
}
