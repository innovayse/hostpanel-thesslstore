namespace Innovayse.Hostpanel.Plugins.TheSslStore.Domain;

/// <summary>
/// The answer of a call that reached the partner API and was read: the value, or a refusal. The API reports a refusal in
/// the body of an HTTP 200 answer, as <c>AuthResponse.isError</c>, with sentences the plugin never reads; it gives no code,
/// so a refusal carries no reason. An answer that leaves the outcome unknown is thrown instead.
/// </summary>
/// <typeparam name="T">The kind of value the call answers.</typeparam>
public sealed class TheSslStoreResult<T>
    where T : class
{
    /// <summary>
    /// Initializes the result.
    /// </summary>
    /// <param name="value">The value, or <see langword="null"/> for a refusal.</param>
    private TheSslStoreResult(T? value)
    {
        Value = value;
    }

    /// <summary>Gets the value; <see langword="null"/> exactly when the API refused.</summary>
    public T? Value { get; }

    /// <summary>Gets a value indicating whether the API refused the call.</summary>
    public bool IsRefused => Value is null;

    /// <summary>
    /// Builds the result of a call the API carried out.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The result.</returns>
    public static TheSslStoreResult<T> Accept(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new TheSslStoreResult<T>(value);
    }

    /// <summary>
    /// Builds the result of a call the API refused.
    /// </summary>
    /// <returns>The result.</returns>
    public static TheSslStoreResult<T> Refuse()
    {
        return new TheSslStoreResult<T>(null);
    }
}
