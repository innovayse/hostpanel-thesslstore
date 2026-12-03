using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Infrastructure;

/// <summary>
/// Sends one <c>POST</c> with a JSON body on the client the host's transport provides and reads its answer within the
/// limits of <see cref="TheSslStoreLimits"/>, which <see cref="PluginHttp"/> keeps. The API answers a refusal inside an
/// HTTP 200 answer, so only 200 and 202 are answers (as the vendor's own client reads them); every other status, a redirect,
/// an answer from another address, an answer that is too large or too slow and an API that cannot be reached is thrown as a
/// <see cref="TheSslStoreApiException"/> that has a kind and no inner exception. It logs the label of the call and the HTTP
/// status, and never the body it sent (which holds the credentials and the CSR) or the one it read.
/// </summary>
internal sealed class TheSslStoreSender
{
    /// <summary>The media type of every request and answer.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>The client from the host's transport; the host owns its connection pool.</summary>
    private readonly HttpClient _client;

    /// <summary>Sends a request under a deadline and reads a body up to a limit.</summary>
    private readonly PluginHttp _http;

    /// <summary>Where the API answers.</summary>
    private readonly TheSslStoreEndpoint _endpoint;

    /// <summary>Structured logger; it never receives a body, a credential or the API's text.</summary>
    private readonly ILogger _logger;

    /// <summary>How much of an answer is read and for how long.</summary>
    private readonly TheSslStoreLimits _limits;

    /// <summary>
    /// Initializes the sender.
    /// </summary>
    /// <param name="client">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the API answers.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    public TheSslStoreSender(HttpClient client, TheSslStoreEndpoint endpoint, ILogger logger, TheSslStoreLimits limits, TimeProvider time)
    {
        _client = client;
        _http = new PluginHttp(time);
        _endpoint = endpoint;
        _logger = logger;
        _limits = limits;
    }

    /// <summary>
    /// Sends a call and reads the text of its answer.
    /// </summary>
    /// <param name="operation">The label of the call, for log lines and exceptions.</param>
    /// <param name="path">The path below <c>/rest/</c>.</param>
    /// <param name="body">The request body; it holds the credentials and is never logged.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The text of an HTTP 200 or 202 answer.</returns>
    /// <exception cref="TheSslStoreApiException">The answer leaves the outcome unknown.</exception>
    public async Task<string> SendAsync(string operation, string path, object body, CancellationToken ct)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, _endpoint.Resolve(path))
        {
            Content = new StringContent(JsonSerializer.Serialize(body, body.GetType(), TheSslStoreJson.WriteOptions), Encoding.UTF8, JsonMediaType),
        };
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(_client, message, _limits.Deadline, ct);
        }
        catch (PluginHttpException exception)
        {
            throw Translate(operation, null, exception);
        }

        using (response)
        {
            try
            {
                RequireApiAnswer(operation, response);
                var bytes = await _http.ReadBoundedAsync(response, _limits.MaxBodyBytes, _limits.Deadline, ct);
                _logger.LogDebug("TheSSLStore {Operation} answered HTTP {Status}.", operation, (int)response.StatusCode);
                return Encoding.UTF8.GetString(bytes);
            }
            catch (PluginHttpException exception)
            {
                throw Translate(operation, response.StatusCode, exception);
            }
        }
    }

    /// <summary>
    /// Turns a fault of the HTTP helper into the plugin's own exception. This is the one place the faults are mapped.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/> when no answer had arrived.</param>
    /// <param name="exception">The fault; it holds no address, and nothing of it is logged.</param>
    /// <returns>The exception to throw.</returns>
    /// <exception cref="InvalidOperationException">The fault is not one the helper defines.</exception>
    private static TheSslStoreApiException Translate(string operation, HttpStatusCode? status, PluginHttpException exception)
    {
        switch (exception.Fault)
        {
            case PluginHttpFault.TooLarge:
                return Unexpected(operation, status, "the answer is larger than the plugin reads");
            case PluginHttpFault.UnexpectedHost:
                return Unexpected(operation, status, "the answer did not come from the API's address");
            case PluginHttpFault.TimedOut:
                return new TheSslStoreApiException(TheSslStoreApiFailureKind.TimedOut, operation, "the API did not answer within the deadline");
            case PluginHttpFault.Transport:
                return new TheSslStoreApiException(TheSslStoreApiFailureKind.Unreachable, operation, "the API could not be reached");
            default:
                throw new InvalidOperationException("Unknown HTTP fault.");
        }
    }

    /// <summary>
    /// Builds the exception of an answer the plugin cannot act on, naming its HTTP status when there is one.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="problem">The short problem.</param>
    /// <returns>The exception.</returns>
    private static TheSslStoreApiException Unexpected(string operation, HttpStatusCode? status, string problem)
    {
        return status is { } code
            ? new TheSslStoreApiException(TheSslStoreApiFailureKind.Unexpected, operation, code, problem)
            : new TheSslStoreApiException(TheSslStoreApiFailureKind.Unexpected, operation, problem);
    }

    /// <summary>
    /// Makes sure an answer is an HTTP 200 or 202 from the API's own address. The transport the host provides may follow
    /// redirects, so the address the answer finally came from is checked as well.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="response">The answer, whose headers have been read.</param>
    /// <exception cref="TheSslStoreApiException">The status is not 200 or 202.</exception>
    /// <exception cref="PluginHttpException">The answer came from another address.</exception>
    private void RequireApiAnswer(string operation, HttpResponseMessage response)
    {
        PluginHttp.EnsureFinalHost(response, _endpoint.BaseAddress);
        if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Accepted)
        {
            return;
        }

        var kind = (int)response.StatusCode >= (int)HttpStatusCode.InternalServerError
            ? TheSslStoreApiFailureKind.ServerError
            : TheSslStoreApiFailureKind.Unexpected;
        throw new TheSslStoreApiException(kind, operation, response.StatusCode, "the API did not answer 200 or 202");
    }
}
