using Wallet.Application.Abstractions;
using Wallet.Application.Events;
using Wallet.Application.Exceptions;
using Wallet.Application.Idempotency;

namespace Wallet.Application.Deposits;

public sealed record DepositCommand(string IdempotencyKey, Guid AccountId, decimal Amount)
{
    public string Fingerprint() => RequestFingerprint.Create("deposit", AccountId, Amount);
}

public sealed record DepositResult(Guid DepositId, Guid AccountId, decimal Amount, decimal BalanceAfter, DateTimeOffset OccurredAt);

public sealed class DepositHandler(
    IAccountRepository accounts,
    IOutbox outbox,
    IIdempotencyStore idempotency,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public Task<DepositResult> HandleAsync(DepositCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return unitOfWork.ExecuteAsync(async token =>
        {
            var fingerprint = command.Fingerprint();
            var replay = await IdempotentOperation.TryReplayAsync<DepositResult>(idempotency, command.IdempotencyKey, fingerprint, token);
            if (replay is not null)
            {
                return replay;
            }

            // Locking matters for deposits too: two deposits reading the same balance
            // at the same time would otherwise overwrite each other (lost update).
            var locked = await accounts.GetForUpdateAsync([command.AccountId], token);
            var account = locked.SingleOrDefault(a => a.Id == command.AccountId)
                ?? throw new AccountNotFoundException(command.AccountId);

            account.Deposit(command.Amount);

            var now = clock.GetUtcNow();
            var result = new DepositResult(Guid.CreateVersion7(now), account.Id, command.Amount, account.Balance, now);

            outbox.Add(new DepositCompleted(Guid.CreateVersion7(now), result.DepositId, account.Id, command.Amount, account.Balance, now));
            idempotency.Add(IdempotencyRecord.Create(command.IdempotencyKey, fingerprint, result, now));

            return result;
        }, cancellationToken);
    }
}
