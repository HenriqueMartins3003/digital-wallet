using Wallet.Application.Abstractions;
using Wallet.Application.Events;
using Wallet.Application.Exceptions;
using Wallet.Application.Idempotency;

namespace Wallet.Application.Transfers;

public sealed record TransferCommand(string IdempotencyKey, Guid SourceAccountId, Guid DestinationAccountId, decimal Amount)
{
    public string Fingerprint() => RequestFingerprint.Create("transfer", SourceAccountId, DestinationAccountId, Amount);
}

public sealed record TransferResult(
    Guid TransferId,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    decimal SourceBalanceAfter,
    DateTimeOffset OccurredAt);

public sealed class TransferHandler(
    IAccountRepository accounts,
    IOutbox outbox,
    IIdempotencyStore idempotency,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public Task<TransferResult> HandleAsync(TransferCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        return unitOfWork.ExecuteAsync(async token =>
        {
            var fingerprint = command.Fingerprint();
            var replay = await IdempotentOperation.TryReplayAsync<TransferResult>(idempotency, command.IdempotencyKey, fingerprint, token);
            if (replay is not null)
            {
                return replay;
            }

            var locked = await accounts.GetForUpdateAsync([command.SourceAccountId, command.DestinationAccountId], token);
            var source = locked.SingleOrDefault(a => a.Id == command.SourceAccountId)
                ?? throw new AccountNotFoundException(command.SourceAccountId);
            var destination = locked.SingleOrDefault(a => a.Id == command.DestinationAccountId)
                ?? throw new AccountNotFoundException(command.DestinationAccountId);

            // The domain validates the amount, the same-account case and the balance.
            source.TransferTo(destination, command.Amount);

            var now = clock.GetUtcNow();
            var result = new TransferResult(
                Guid.CreateVersion7(now), source.Id, destination.Id, command.Amount, source.Balance, now);

            outbox.Add(new TransferCompleted(
                Guid.CreateVersion7(now), result.TransferId, source.Id, destination.Id,
                command.Amount, source.Balance, destination.Balance, now));
            idempotency.Add(IdempotencyRecord.Create(command.IdempotencyKey, fingerprint, result, now));

            return result;
        }, cancellationToken);
    }
}
