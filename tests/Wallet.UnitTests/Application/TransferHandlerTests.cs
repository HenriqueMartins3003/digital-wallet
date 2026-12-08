using NSubstitute;
using Wallet.Application.Abstractions;
using Wallet.Application.Events;
using Wallet.Application.Exceptions;
using Wallet.Application.Idempotency;
using Wallet.Application.Transfers;
using Wallet.Domain.Accounts;
using Wallet.Domain.Exceptions;
using Wallet.UnitTests.Fakes;

namespace Wallet.UnitTests.Application;

public class TransferHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private const string Key = "transfer-key-1";

    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly IOutbox _outbox = Substitute.For<IOutbox>();
    private readonly IIdempotencyStore _idempotency = Substitute.For<IIdempotencyStore>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly TransferHandler _handler;

    private readonly Account _source;
    private readonly Account _destination;

    public TransferHandlerTests()
    {
        _clock.GetUtcNow().Returns(Now);
        _handler = new TransferHandler(_accounts, _outbox, _idempotency, new InlineUnitOfWork(), _clock);

        _source = Account.Open("Source", Now);
        _source.Deposit(100m);
        _destination = Account.Open("Destination", Now);

        _accounts.GetForUpdateAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([_source, _destination]);
    }

    [Fact]
    public async Task Transfers_and_saves_event_and_idempotency_record()
    {
        var command = new TransferCommand(Key, _source.Id, _destination.Id, 30m);

        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        _source.Balance.ShouldBe(70m);
        _destination.Balance.ShouldBe(30m);
        result.SourceBalanceAfter.ShouldBe(70m);
        _outbox.Received(1).Add(Arg.Is<TransferCompleted>(e =>
            e.TransferId == result.TransferId
            && e.SourceAccountId == _source.Id
            && e.DestinationAccountId == _destination.Id
            && e.Amount == 30m
            && e.SourceBalanceAfter == 70m
            && e.DestinationBalanceAfter == 30m));
        _idempotency.Received(1).Add(Arg.Is<IdempotencyRecord>(r =>
            r.Key == Key && r.RequestFingerprint == command.Fingerprint()));
    }

    [Fact]
    public async Task Locks_both_accounts_in_a_single_call()
    {
        await _handler.HandleAsync(new TransferCommand(Key, _source.Id, _destination.Id, 30m), TestContext.Current.CancellationToken);

        await _accounts.Received(1).GetForUpdateAsync(
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Count == 2 && ids.Contains(_source.Id) && ids.Contains(_destination.Id)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Replays_saved_result_without_transferring_again()
    {
        var command = new TransferCommand(Key, _source.Id, _destination.Id, 30m);
        var saved = new TransferResult(Guid.NewGuid(), _source.Id, _destination.Id, 30m, 70m, Now);
        _idempotency.FindAsync(Key, Arg.Any<CancellationToken>())
            .Returns(IdempotencyRecord.Create(Key, command.Fingerprint(), saved, Now));

        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        result.ShouldBe(saved);
        _source.Balance.ShouldBe(100m);
        await _accounts.DidNotReceive().GetForUpdateAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>());
        _outbox.DidNotReceive().Add(Arg.Any<IIntegrationEvent>());
    }

    [Fact]
    public async Task Rejects_same_key_with_a_different_request()
    {
        var original = new TransferCommand(Key, _source.Id, _destination.Id, 30m);
        var saved = new TransferResult(Guid.NewGuid(), _source.Id, _destination.Id, 30m, 70m, Now);
        _idempotency.FindAsync(Key, Arg.Any<CancellationToken>())
            .Returns(IdempotencyRecord.Create(Key, original.Fingerprint(), saved, Now));

        var changed = original with { Amount = 99m };

        await Should.ThrowAsync<IdempotencyKeyReusedException>(
            () => _handler.HandleAsync(changed, TestContext.Current.CancellationToken));

        _source.Balance.ShouldBe(100m);
        _outbox.DidNotReceive().Add(Arg.Any<IIntegrationEvent>());
    }

    [Fact]
    public async Task Insufficient_funds_changes_nothing()
    {
        await Should.ThrowAsync<InsufficientFundsException>(
            () => _handler.HandleAsync(new TransferCommand(Key, _source.Id, _destination.Id, 500m), TestContext.Current.CancellationToken));

        _source.Balance.ShouldBe(100m);
        _destination.Balance.ShouldBe(0m);
        _outbox.DidNotReceive().Add(Arg.Any<IIntegrationEvent>());
        _idempotency.DidNotReceive().Add(Arg.Any<IdempotencyRecord>());
    }

    [Fact]
    public async Task Throws_not_found_when_destination_does_not_exist()
    {
        var missing = Guid.NewGuid();

        var error = await Should.ThrowAsync<AccountNotFoundException>(
            () => _handler.HandleAsync(new TransferCommand(Key, _source.Id, missing, 30m), TestContext.Current.CancellationToken));

        error.Message.ShouldContain(missing.ToString());
        _source.Balance.ShouldBe(100m);
        _outbox.DidNotReceive().Add(Arg.Any<IIntegrationEvent>());
    }
}
