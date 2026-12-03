using System.Net;
using Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Exceptions;

/// <summary>
/// An answer of the partner API that leaves the outcome of an operation unknown: a server error, an HTTP status other than
/// 200 or 202, a body that is not the expected JSON, an answer that is too large or too slow, or an API that cannot be
/// reached. The host treats the operation as unfinished and retries it. The message names the operation, the HTTP status
/// and a short problem, and nothing else: no response body, no address, no partner code, no token and no CSR. The exception
/// never carries an inner exception, because the message of a transport fault holds the host and the port.
/// </summary>
public sealed class TheSslStoreApiException : Exception
{
    /// <summary>
    /// Initializes the exception for a call that has no HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>order status</c>.</param>
    /// <param name="problem">What was wrong, in words that carry no vendor text and no caller value.</param>
    public TheSslStoreApiException(TheSslStoreApiFailureKind kind, string operation, string problem)
        : base($"TheSSLStore {operation}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for an answer of the partner API.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>order status</c>.</param>
    /// <param name="httpStatus">The HTTP status the API answered.</param>
    /// <param name="problem">What was wrong with the answer, in words that carry no vendor text and no caller value.</param>
    public TheSslStoreApiException(TheSslStoreApiFailureKind kind, string operation, HttpStatusCode httpStatus, string problem)
        : base($"TheSSLStore {operation} failed with HTTP {(int)httpStatus}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Gets why the outcome is unknown.
    /// </summary>
    public TheSslStoreApiFailureKind Kind { get; }
}
