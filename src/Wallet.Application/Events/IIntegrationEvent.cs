namespace Wallet.Application.Events;

public interface IIntegrationEvent
{
    Guid EventId { get; }

    /// <summary>Name used as the message type and routing key, for example "transfer.completed".</summary>
    string EventType { get; }

    DateTimeOffset OccurredAt { get; }
}
