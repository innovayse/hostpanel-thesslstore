namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain.Enums;

/// <summary>
/// Why a call to the partner API ended with an unknown outcome and was thrown as a
/// <see cref="Exceptions.TheSslStoreApiException"/>. A caller decides from the kind, never from the message. The values start
/// at 1 and are never renumbered.
/// </summary>
public enum TheSslStoreApiFailureKind
{
    /// <summary>An answer the plugin cannot act on: an HTTP status other than 200 or 202, a redirect, a body that is not the expected JSON or is too large, or an answer from another host.</summary>
    Unexpected = 1,

    /// <summary>The partner API answered HTTP 500 or above.</summary>
    ServerError = 2,

    /// <summary>The partner API could not be reached, or the connection broke before the answer was complete.</summary>
    Unreachable = 3,

    /// <summary>The partner API did not answer within the deadline of one call.</summary>
    TimedOut = 4,
}
