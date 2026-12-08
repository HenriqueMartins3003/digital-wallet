using Wallet.Domain.Accounts;

namespace Wallet.Application.Accounts;

public sealed record AccountResult(Guid Id, string OwnerName, decimal Balance, DateTimeOffset CreatedAt)
{
    public static AccountResult From(Account account) =>
        new(account.Id, account.OwnerName, account.Balance, account.CreatedAt);
}
