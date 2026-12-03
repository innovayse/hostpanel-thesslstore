using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application;

/// <summary>
/// Ends an order. A cancel is a refund request, the vendor's way to cancel an order that is not issued; the vendor decides
/// the refund later, so the cancel answers <see cref="PanelOperationOutcome.Pending"/> until the refund status says it is
/// approved. A revoke is sent only for an issued certificate, once, and answers <c>Pending</c> until the status word says it
/// is revoked. Both read the order first, and both write their mark to the plugin store before the request leaves, so a crash
/// between the request and its answer never leads to a blind second request: a repeat reconciles with the vendor instead. A
/// refusal of the request clears the mark, because the vendor's refusal means nothing was requested.
/// </summary>
internal sealed class TheSslStoreTerminationOperations
{
    /// <summary>
    /// Structured logger; it receives the host's service id and never the host's reason or the vendor's text.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public TheSslStoreTerminationOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Cancels an order that is not issued with a refund request.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="context">The account, the order and the host's reason.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Pending</c> while the refund is decided, <c>Succeeded</c> or <c>AlreadyApplied</c> once it is approved or the order
    /// has ended, <c>NotFound</c>, or <c>Refused</c> for an issued certificate or a refused request.
    /// </returns>
    public async Task<PanelActionResult> CancelAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        CertificateActionContext context,
        CancellationToken ct)
    {
        if (TheSslStoreOrderReads.OrderIdOf(context.Service.ProvisioningRef) is not { } orderId)
        {
            return PanelActionResult.NotFound();
        }

        var read = await TheSslStoreOrderReads.ReadAsync(api, map, orderId, ct);
        if (read.Value is not { } order)
        {
            return new PanelActionResult(read.Outcome, read.Reason);
        }

        switch (TheSslStoreStatusWords.Read(order.MajorStatus))
        {
            case CertificateStatus.Cancelled or CertificateStatus.Rejected or CertificateStatus.Revoked or CertificateStatus.Expired:
                return PanelActionResult.AlreadyDone();
            case CertificateStatus.Issued:
                // An issued certificate is not cancelled; the host decides whether to revoke it.
                return PanelActionResult.Refused(PanelRefusalReason.Other);
            default:
                return await RefundAsync(api, map, context, orderId, ct);
        }
    }

    /// <summary>
    /// Revokes an issued certificate.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="context">The account, the order and the host's reason.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Pending</c> once the request is made, <c>AlreadyApplied</c> for a revoked certificate, <c>NotFound</c>, or
    /// <c>Refused</c> (<see cref="PanelRefusalReason.NotIssuedYet"/> before issuance).
    /// </returns>
    public async Task<PanelActionResult> RevokeAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        CertificateActionContext context,
        CancellationToken ct)
    {
        if (TheSslStoreOrderReads.OrderIdOf(context.Service.ProvisioningRef) is not { } orderId)
        {
            return PanelActionResult.NotFound();
        }

        var read = await TheSslStoreOrderReads.ReadAsync(api, map, orderId, ct);
        if (read.Value is not { } order)
        {
            return new PanelActionResult(read.Outcome, read.Reason);
        }

        switch (TheSslStoreStatusWords.Read(order.MajorStatus))
        {
            case CertificateStatus.Revoked:
                return PanelActionResult.AlreadyDone();
            case CertificateStatus.Issued:
                break;
            case CertificateStatus.Cancelled or CertificateStatus.Rejected or CertificateStatus.Expired:
                return PanelActionResult.Refused(PanelRefusalReason.Other);
            default:
                return PanelActionResult.Refused(PanelRefusalReason.NotIssuedYet);
        }

        if (await map.IsRevokeRequestedAsync(orderId, ct))
        {
            return PanelActionResult.Pending();
        }

        // The mark is written before the request leaves. A repeat that finds it reconciles through the status word read above
        // (revoked answers AlreadyApplied, issued answers Pending) and never sends the request again.
        await map.SaveRevokeAsync(orderId, ct);
        var revoked = await api.RequestRevokeAsync(orderId, ct);
        if (revoked.IsRefused)
        {
            await map.ForgetRevokeAsync(orderId, ct);
            _logger.LogWarning("TheSSLStore refused the revocation of service {ServiceId}.", context.Service.ServiceId);
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        return PanelActionResult.Pending();
    }

    /// <summary>
    /// Asks for the refund of an order once, then reads the decision on every later call. A mark whose request has no answer
    /// recorded is reconciled with the refund status first: the vendor's request is adopted when it holds one, and the request
    /// is sent only when the vendor answers that it holds none.
    /// </summary>
    /// <param name="api">The partner API.</param>
    /// <param name="map">What the plugin remembers about its orders.</param>
    /// <param name="context">The account, the order and the host's reason.</param>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c> or <c>AlreadyApplied</c> once the refund is approved, <c>Pending</c> before, or a refusal.</returns>
    private async Task<PanelActionResult> RefundAsync(
        ITheSslStoreApi api,
        ITheSslStoreOrderMap map,
        CertificateActionContext context,
        string orderId,
        CancellationToken ct)
    {
        var mark = await map.FindRefundAsync(orderId, ct);
        if (mark is { IsConfirmed: true })
        {
            var status = await api.GetRefundAsync(orderId, mark.RefundRequestId, ct);
            if (status.Value is not { } decision)
            {
                _logger.LogWarning("TheSSLStore refused the refund status of service {ServiceId}.", context.Service.ServiceId);
                return PanelActionResult.Refused(PanelRefusalReason.Other);
            }

            return decision.IsApproved ? PanelActionResult.AlreadyDone() : PanelActionResult.Pending();
        }

        if (mark is not null)
        {
            // An earlier request may have reached the vendor before its answer was lost: ask before sending again.
            var held = await api.GetRefundAsync(orderId, null, ct);
            if (held.Value is { } earlier)
            {
                await map.SaveRefundAsync(orderId, earlier.RefundRequestId, ct);
                return earlier.IsApproved ? PanelActionResult.AlreadyDone() : PanelActionResult.Pending();
            }
        }
        else
        {
            // The mark is written before the request leaves, so a crash before its answer never leads to a blind repeat.
            await map.MarkRefundPendingAsync(orderId, ct);
        }

        var refund = await api.RequestRefundAsync(orderId, context.Reason, ct);
        if (refund.Value is not { } request)
        {
            await map.ForgetRefundAsync(orderId, ct);
            _logger.LogWarning("TheSSLStore refused the refund request of service {ServiceId}.", context.Service.ServiceId);
            return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        await map.SaveRefundAsync(orderId, request.RefundRequestId, ct);
        return request.IsApproved ? PanelActionResult.Done() : PanelActionResult.Pending();
    }
}
