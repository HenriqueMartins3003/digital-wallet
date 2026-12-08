namespace Wallet.Application.Events;

public sealed record TransferCompleted(
    Guid EventId,
    Guid TransferId,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    decimal SourceBalanceAfter,
    decimal DestinationBalanceAfter,
    DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public string EventType => "transfer.completed";
}
