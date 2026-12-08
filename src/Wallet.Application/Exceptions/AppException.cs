using Wallet.Application.Idempotency;

namespace Wallet.Application.Exceptions;

/// <summary>
/// Base for expected errors raised by the use cases. Each one carries a code the API returns to clients.
/// </summary>
public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Becomes 404 in the API.</summary>
public sealed class AccountNotFoundException(Guid accountId)
    : AppException("account_not_found", $"Account {accountId} was not found.");

/// <summary>Becomes 422 in the API: the key was already used for a different request.</summary>
public sealed class IdempotencyKeyReusedException(string key)
    : AppException("idempotency_key_reused", $"Idempotency key '{key}' was already used for a different request.");

/// <summary>Becomes 400 in the API.</summary>
public sealed class InvalidIdempotencyKeyException()
    : AppException("invalid_idempotency_key", $"The Idempotency-Key header is required and must have at most {IdempotencyRecord.KeyMaxLength} characters.");

/// <summary>
/// Becomes 409 in the API: another request with the same key is running right now.
/// Raised by the infrastructure when two requests try to save the same key at the same time.
/// </summary>
public sealed class IdempotencyKeyInUseException(string key)
    : AppException("idempotency_key_in_use", $"Another request with idempotency key '{key}' is being processed. Retry shortly.");
