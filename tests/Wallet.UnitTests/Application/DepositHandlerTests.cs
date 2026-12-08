using NSubstitute;
using Wallet.Application.Abstractions;
using Wallet.Application.Deposits;
using Wallet.Application.Events;
using Wallet.Application.Exceptions;
using Wallet.Application.Idempotency;
using Wallet.Domain.Accounts;
using Wallet.UnitTests.Fakes;

namespace Wallet.UnitTests.Application;

public class DepositHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private const string Key = "deposit-key-1";

    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly IOutbox _outbox = Substitute.For<IOutbox>();
    private readonly IIdempotencyStore _idempotency = Substitute.For<IIdempotencyStore>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly DepositHandler _handler;

    public DepositHandlerTests()
    {
        _clock.GetUtcNow().Returns(Now);
        _handler = new DepositHandler(_accounts, _outbox, _idempotency, new InlineUnitOfWork(), _clock);
    }

    [Fact]
    public async Task Deposits_and_saves_event_and_idempotency_record()
    {
        var account = Account.Open("Maria", Now);
        _accounts.GetForUpdateAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([account]);

        var result = await _handler.HandleAsync(new DepositCommand(Key, account.Id, 50m), TestContext.Current.CancellationToken);

        account.Balance.ShouldBe(50m);
        result.BalanceAfter.ShouldBe(50m);
        _outbox.Received(1).Add(Arg.Is<DepositCompleted>(e =>
            e.DepositId == result.DepositId && e.AccountId == account.Id && e.Amount == 50m && e.BalanceAfter == 50m));
        _idempotency.Received(1).Add(Arg.Is<IdempotencyRecord>(r => r.Key == Key));
    }

    [Fact]
    public async Task Replays_saved_result_without_depositing_again()
    {
        var command = new DepositCommand(Key, Guid.NewGuid(), 50m);
        var saved = new DepositResult(Guid.NewGuid(), command.AccountId, 50m, 50m, Now);
        _idempotency.FindAsync(Key, Arg.Any<CancellationToken>())
            .Returns(IdempotencyRecord.Create(Key, command.Fingerprint(), saved, Now));

        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        result.ShouldBe(saved);
        await _accounts.DidNotReceive().GetForUpdateAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>());
        _outbox.DidNotReceive().Add(Arg.Any<IIntegrationEvent>());
    }

    [Fact]
    public async Task Throws_not_found_when_account_does_not_exist()
    {
        _accounts.GetForUpdateAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);

        await Should.ThrowAsync<AccountNotFoundException>(
            () => _handler.HandleAsync(new DepositCommand(Key, Guid.NewGuid(), 50m), TestContext.Current.CancellationToken));

        _outbox.DidNotReceive().Add(Arg.Any<IIntegrationEvent>());
        _idempotency.DidNotReceive().Add(Arg.Any<IdempotencyRecord>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejects_missing_idempotency_key(string key)
    {
        await Should.ThrowAsync<InvalidIdempotencyKeyException>(
            () => _handler.HandleAsync(new DepositCommand(key, Guid.NewGuid(), 50m), TestContext.Current.CancellationToken));
    }
}
