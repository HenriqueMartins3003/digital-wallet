namespace Wallet.Application.Events;

public sealed record DepositCompleted(
    Guid EventId,
    Guid DepositId,
    Guid AccountId,
    decimal Amount,
    decimal BalanceAfter,
    DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public string EventType => "deposit.completed";
}
