using Wallet.Application.Abstractions;
using Wallet.Application.Exceptions;

namespace Wallet.Application.Accounts;

public sealed class GetAccountHandler(IAccountRepository accounts)
{
    public async Task<AccountResult> HandleAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken)
            ?? throw new AccountNotFoundException(accountId);

        return AccountResult.From(account);
    }
}
