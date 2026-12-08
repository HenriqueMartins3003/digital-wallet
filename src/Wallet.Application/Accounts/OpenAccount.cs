using Wallet.Application.Abstractions;
using Wallet.Domain.Accounts;

namespace Wallet.Application.Accounts;

public sealed record OpenAccountCommand(string OwnerName);

public sealed class OpenAccountHandler(IAccountRepository accounts, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public Task<AccountResult> HandleAsync(OpenAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return unitOfWork.ExecuteAsync(_ =>
        {
            var account = Account.Open(command.OwnerName, clock.GetUtcNow());
            accounts.Add(account);
            return Task.FromResult(AccountResult.From(account));
        }, cancellationToken);
    }
}
