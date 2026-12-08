using Wallet.Application.Abstractions;

namespace Wallet.UnitTests.Fakes;

/// <summary>
/// Runs the operation directly, without a database. Enough for unit tests:
/// transactions are covered by the integration tests.
/// </summary>
public sealed class InlineUnitOfWork : IUnitOfWork
{
    public Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken) =>
        operation(cancellationToken);
}
