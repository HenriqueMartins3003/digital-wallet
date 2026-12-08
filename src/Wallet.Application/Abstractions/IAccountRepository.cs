using Wallet.Domain.Accounts;

namespace Wallet.Application.Abstractions;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Loads the accounts and locks their rows until the current transaction ends.
    /// Rows are always locked in the same order (by id), so two opposite transfers
    /// (A to B and B to A) cannot deadlock each other.
    /// </summary>
    Task<IReadOnlyList<Account>> GetForUpdateAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    void Add(Account account);
}
