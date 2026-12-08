using Wallet.Application.Abstractions;
using Wallet.Application.Exceptions;

namespace Wallet.Application.Idempotency;

internal static class IdempotentOperation
{
    /// <summary>
    /// Returns the saved result when this key was already used for the same request,
    /// or null when the operation still has to run.
    /// </summary>
    public static async Task<TResult?> TryReplayAsync<TResult>(
        IIdempotencyStore store,
        string key,
        string fingerprint,
        CancellationToken cancellationToken)
        where TResult : class
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > IdempotencyRecord.KeyMaxLength)
        {
            throw new InvalidIdempotencyKeyException();
        }

        var record = await store.FindAsync(key, cancellationToken);
        if (record is null)
        {
            return null;
        }

        if (record.RequestFingerprint != fingerprint)
        {
            throw new IdempotencyKeyReusedException(key);
        }

        return record.ReadResult<TResult>();
    }
}
