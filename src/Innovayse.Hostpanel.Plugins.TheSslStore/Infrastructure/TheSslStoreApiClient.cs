using System.Text.Json;
using Hostpanel.Sdk.Plugins.Certificates;
using Innovayse.Hostpanel.Plugins.TheSslStore.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure;

/// <summary>
/// The partner API of one partner account, over the host's transport. Every body carries the credentials in its
/// <c>AuthRequest</c> member. An answer whose <c>AuthResponse.isError</c> is <see langword="true"/> is a refusal; its
/// sentences are not even mapped. An answer that is not the expected JSON is thrown.
/// </summary>
internal sealed class TheSslStoreApiClient : ITheSslStoreApi
{
    /// <summary>Sends the calls.</summary>
    private readonly TheSslStoreSender _sender;

    /// <summary>Where the API answers and the credentials of the account.</summary>
    private readonly TheSslStoreEndpoint _endpoint;

    /// <summary>
    /// Initializes the client.
    /// </summary>
    /// <param name="client">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the API answers and the credentials of the account.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    public TheSslStoreApiClient(HttpClient client, TheSslStoreEndpoint endpoint, TimeProvider time, ILogger logger, TheSslStoreLimits limits)
    {
        _endpoint = endpoint;
        _sender = new TheSslStoreSender(client, endpoint, logger, limits, time);
    }

    /// <inheritdoc/>
    public async Task<TheSslStoreResult<IReadOnlyList<TheSslStoreProduct>>> QueryProductsAsync(int productType, CancellationToken ct)
    {
        const string operation = TheSslStoreOperations.ProductQuery;
        var body = new TheSslStoreProductQueryWire { AuthRequest = _endpoint.Authentication(), ProductType = productType };
        var text = await _sender.SendAsync(operation, TheSslStorePaths.ProductQuery, body, ct);
        var products = ReadProducts(operation, text);
        if (products.Any(IsRefusal))
        {
            return TheSslStoreResult<IReadOnlyList<TheSslStoreProduct>>.Refuse();
        }

        IReadOnlyList<TheSslStoreProduct> mapped = products.Select(product => TheSslStoreWireMapper.ToProduct(product, productType)).ToList();
        return TheSslStoreResult<IReadOnlyList<TheSslStoreProduct>>.Accept(mapped);
    }

    /// <inheritdoc/>
    public async Task<TheSslStoreResult<TheSslStoreOrder>> PlaceOrderAsync(CertificateOrderContext order, string? renewalOf, CancellationToken ct)
    {
        var body = TheSslStoreWireMapper.ToNewOrder(_endpoint.Authentication(), order, renewalOf);
        return await OrderCallAsync(TheSslStoreOperations.NewOrder, TheSslStoreUnverifiedWire.NewOrderPath, body, ct);
    }

    /// <inheritdoc/>
    public Task<TheSslStoreResult<TheSslStoreOrder>> GetOrderAsync(string orderId, CancellationToken ct)
    {
        var body = new TheSslStoreOrderLookupWire { AuthRequest = _endpoint.Authentication(), TheSslStoreOrderId = orderId };
        return OrderCallAsync(TheSslStoreOperations.OrderStatus, TheSslStorePaths.OrderStatus, body, ct);
    }

    /// <inheritdoc/>
    public Task<TheSslStoreResult<TheSslStoreOrder>> FindOrderAsync(string customOrderId, CancellationToken ct)
    {
        var body = new TheSslStoreOrderLookupWire { AuthRequest = _endpoint.Authentication(), CustomOrderId = customOrderId };
        return OrderCallAsync(TheSslStoreOperations.OrderStatus, TheSslStorePaths.OrderStatus, body, ct);
    }

    /// <inheritdoc/>
    public async Task<TheSslStoreResult<IReadOnlyList<string>>> DownloadAsync(string orderId, CancellationToken ct)
    {
        const string operation = TheSslStoreOperations.Download;
        var body = new TheSslStoreOrderLookupWire { AuthRequest = _endpoint.Authentication(), TheSslStoreOrderId = orderId };
        var text = await _sender.SendAsync(operation, TheSslStorePaths.OrderDownload, body, ct);
        var answer = Read<TheSslStoreDownloadWire>(operation, text);
        if (IsRefusal(answer))
        {
            return TheSslStoreResult<IReadOnlyList<string>>.Refuse();
        }

        IReadOnlyList<string> files = (answer.Certificates ?? [])
            .Select(file => file.FileContent)
            .OfType<string>()
            .ToList();
        return TheSslStoreResult<IReadOnlyList<string>>.Accept(files);
    }

    /// <inheritdoc/>
    public Task<TheSslStoreResult<TheSslStoreOrder>> ReissueAsync(string orderId, CertificateReissueContext reissue, bool isWildcard, CancellationToken ct)
    {
        var body = TheSslStoreWireMapper.ToReissue(_endpoint.Authentication(), orderId, reissue, isWildcard);
        return OrderCallAsync(TheSslStoreOperations.Reissue, TheSslStorePaths.OrderReissue, body, ct);
    }

    /// <inheritdoc/>
    public Task<TheSslStoreResult<TheSslStoreRefund>> RequestRefundAsync(string orderId, string reason, CancellationToken ct)
    {
        var body = new TheSslStoreOrderLookupWire { AuthRequest = _endpoint.Authentication(), TheSslStoreOrderId = orderId, RefundReason = reason };
        return RefundCallAsync(TheSslStoreOperations.RefundRequest, TheSslStorePaths.RefundRequest, body, ct);
    }

    /// <inheritdoc/>
    public Task<TheSslStoreResult<TheSslStoreRefund>> GetRefundAsync(string orderId, string? refundRequestId, CancellationToken ct)
    {
        var body = new TheSslStoreOrderLookupWire { AuthRequest = _endpoint.Authentication(), TheSslStoreOrderId = orderId, RefundRequestId = refundRequestId };
        return RefundCallAsync(TheSslStoreOperations.RefundStatus, TheSslStorePaths.RefundStatus, body, ct);
    }

    /// <inheritdoc/>
    public Task<TheSslStoreResult<TheSslStoreOrder>> RequestRevokeAsync(string orderId, CancellationToken ct)
    {
        var body = new TheSslStoreOrderLookupWire { AuthRequest = _endpoint.Authentication(), TheSslStoreOrderId = orderId };
        return OrderCallAsync(TheSslStoreOperations.Revoke, TheSslStoreUnverifiedWire.RevokePath, body, ct);
    }

    /// <summary>
    /// Tells whether an answer is a refusal.
    /// </summary>
    /// <param name="answer">The answer.</param>
    /// <returns><see langword="true"/> when its <c>AuthResponse.isError</c> is set.</returns>
    private static bool IsRefusal(TheSslStoreAnswerWire answer)
    {
        return answer.AuthResponse?.IsError == true;
    }

    /// <summary>
    /// Reads an answer that is one JSON object.
    /// </summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="text">The text of the answer.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="TheSslStoreApiException">The text is not the expected JSON.</exception>
    private static TWire Read<TWire>(string operation, string text)
        where TWire : TheSslStoreAnswerWire
    {
        try
        {
            return JsonSerializer.Deserialize<TWire>(text, TheSslStoreJson.ReadOptions)
                ?? throw new TheSslStoreApiException(TheSslStoreApiFailureKind.Unexpected, operation, "the answer is empty");
        }
        catch (JsonException)
        {
            throw new TheSslStoreApiException(TheSslStoreApiFailureKind.Unexpected, operation, "the answer is not the expected JSON");
        }
    }

    /// <summary>
    /// Reads the answer of the product query: a JSON array of products, or one object (a refusal comes as an object or as an
    /// array whose items carry the refusal).
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="text">The text of the answer.</param>
    /// <returns>The products as answered.</returns>
    /// <exception cref="TheSslStoreApiException">The text is not the expected JSON.</exception>
    private static List<TheSslStoreProductWire> ReadProducts(string operation, string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
            {
                return root.Deserialize<List<TheSslStoreProductWire>>(TheSslStoreJson.ReadOptions) ?? [];
            }

            if (root.ValueKind == JsonValueKind.Object && root.Deserialize<TheSslStoreProductWire>(TheSslStoreJson.ReadOptions) is { } single)
            {
                return [single];
            }

            throw new TheSslStoreApiException(TheSslStoreApiFailureKind.Unexpected, operation, "the answer is not the expected JSON");
        }
        catch (JsonException)
        {
            throw new TheSslStoreApiException(TheSslStoreApiFailureKind.Unexpected, operation, "the answer is not the expected JSON");
        }
    }

    /// <summary>
    /// Sends a call that answers an order.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below <c>/rest/</c>.</param>
    /// <param name="body">The request body.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, or a refusal.</returns>
    /// <exception cref="TheSslStoreApiException">The answer leaves the outcome unknown.</exception>
    private async Task<TheSslStoreResult<TheSslStoreOrder>> OrderCallAsync(string operation, string path, object body, CancellationToken ct)
    {
        var answer = Read<TheSslStoreOrderWire>(operation, await _sender.SendAsync(operation, path, body, ct));
        return IsRefusal(answer)
            ? TheSslStoreResult<TheSslStoreOrder>.Refuse()
            : TheSslStoreResult<TheSslStoreOrder>.Accept(TheSslStoreWireMapper.ToOrder(answer));
    }

    /// <summary>
    /// Sends a call that answers a refund request.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below <c>/rest/</c>.</param>
    /// <param name="body">The request body.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The refund request, or a refusal.</returns>
    /// <exception cref="TheSslStoreApiException">The answer leaves the outcome unknown.</exception>
    private async Task<TheSslStoreResult<TheSslStoreRefund>> RefundCallAsync(string operation, string path, object body, CancellationToken ct)
    {
        var answer = Read<TheSslStoreOrderWire>(operation, await _sender.SendAsync(operation, path, body, ct));
        return IsRefusal(answer)
            ? TheSslStoreResult<TheSslStoreRefund>.Refuse()
            : TheSslStoreResult<TheSslStoreRefund>.Accept(TheSslStoreWireMapper.ToRefund(answer));
    }
}
