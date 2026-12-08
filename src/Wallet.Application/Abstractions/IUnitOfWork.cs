namespace Wallet.Application.Abstractions;

public interface IUnitOfWork
{
    /// <summary>
    /// Runs the operation inside a database transaction and commits everything it changed
    /// (accounts, outbox messages, idempotency records) together, or nothing at all.
    /// </summary>
    Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken);
}
