using Hostpanel.Sdk.Plugins.Certificates;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to the partner API of one partner account. Every call carries the partner code and the auth
/// token in the <c>AuthRequest</c> member of its JSON body and nowhere else. A call the API refused answers
/// <see cref="TheSslStoreResult{T}.Refuse"/>; an answer that leaves the outcome unknown (a server error, an API that cannot be
/// reached, an answer that is not the expected JSON) is thrown as a <see cref="Domain.Exceptions.TheSslStoreApiException"/>.
/// </summary>
public interface ITheSslStoreApi
{
    /// <summary>
    /// Lists the products of one product type (<c>product/query/</c>).
    /// </summary>
    /// <param name="productType">One of <see cref="TheSslStoreProductTypes.Queried"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The products, or a refusal.</returns>
    Task<TheSslStoreResult<IReadOnlyList<TheSslStoreProduct>>> QueryProductsAsync(int productType, CancellationToken ct);

    /// <summary>
    /// Places a new order under the service reference as its <c>CustomOrderID</c>.
    /// </summary>
    /// <param name="order">The order; its CSR is sent and never logged.</param>
    /// <param name="renewalOf">The vendor's id of the order a renewal renews, or <see langword="null"/> for a first order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order the API answered, or a refusal.</returns>
    Task<TheSslStoreResult<TheSslStoreOrder>> PlaceOrderAsync(CertificateOrderContext order, string? renewalOf, CancellationToken ct);

    /// <summary>
    /// Reads an order by the vendor's order id (<c>order/status/</c>).
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, or a refusal (which is also how the API answers an order it does not hold).</returns>
    Task<TheSslStoreResult<TheSslStoreOrder>> GetOrderAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Reads an order by the reseller's own reference (<c>order/status/</c> with <c>CustomOrderID</c>).
    /// </summary>
    /// <param name="customOrderId">The service reference the order was placed under.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, or a refusal (which is also how the API answers a reference it does not hold).</returns>
    Task<TheSslStoreResult<TheSslStoreOrder>> FindOrderAsync(string customOrderId, CancellationToken ct);

    /// <summary>
    /// Downloads the files of an issued order (<c>order/download/</c>).
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The text of every file, or a refusal.</returns>
    Task<TheSslStoreResult<IReadOnlyList<string>>> DownloadAsync(string orderId, CancellationToken ct);

    /// <summary>
    /// Reissues an order with a new CSR and names (<c>order/reissue/</c>).
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="reissue">The new CSR, names and validation; the CSR is sent and never logged.</param>
    /// <param name="isWildcard">Whether the order is for a wildcard name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order the API answered, or a refusal.</returns>
    Task<TheSslStoreResult<TheSslStoreOrder>> ReissueAsync(string orderId, CertificateReissueContext reissue, bool isWildcard, CancellationToken ct);

    /// <summary>
    /// Asks for the refund of an order, which cancels it (<c>order/refundrequest/</c>).
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="reason">The host's reason, for the vendor's records.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The refund request, or a refusal.</returns>
    Task<TheSslStoreResult<TheSslStoreRefund>> RequestRefundAsync(string orderId, string reason, CancellationToken ct);

    /// <summary>
    /// Reads the refund request of an order (<c>order/refundstatus/</c>).
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="refundRequestId">The id the refund request answered, or <see langword="null"/> when it answered none.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The refund request, or a refusal.</returns>
    Task<TheSslStoreResult<TheSslStoreRefund>> GetRefundAsync(string orderId, string? refundRequestId, CancellationToken ct);

    /// <summary>
    /// Asks for the revocation of an issued certificate, on a path no vendor-owned source confirms (see the README).
    /// </summary>
    /// <param name="orderId">The vendor's order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order the API answered, or a refusal.</returns>
    Task<TheSslStoreResult<TheSslStoreOrder>> RequestRevokeAsync(string orderId, CancellationToken ct);
}
