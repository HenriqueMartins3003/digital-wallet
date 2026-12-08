using Wallet.Application.Events;

namespace Wallet.Application.Abstractions;

/// <summary>
/// Stores events in the same transaction as the business change.
/// A worker publishes them to the message broker afterwards.
/// </summary>
public interface IOutbox
{
    void Add(IIntegrationEvent integrationEvent);
}
