using NSubstitute;
using Wallet.Application.Abstractions;
using Wallet.Application.Accounts;
using Wallet.Application.Exceptions;
using Wallet.Domain.Accounts;
using Wallet.Domain.Exceptions;
using Wallet.UnitTests.Fakes;

namespace Wallet.UnitTests.Application;

public class OpenAccountHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();

    public OpenAccountHandlerTests()
    {
        _clock.GetUtcNow().Returns(Now);
    }

    [Fact]
    public async Task Opens_account_and_adds_it_to_the_repository()
    {
        var handler = new OpenAccountHandler(_accounts, new InlineUnitOfWork(), _clock);

        var result = await handler.HandleAsync(new OpenAccountCommand("Maria"), TestContext.Current.CancellationToken);

        result.OwnerName.ShouldBe("Maria");
        result.Balance.ShouldBe(0m);
        result.CreatedAt.ShouldBe(Now);
        _accounts.Received(1).Add(Arg.Is<Account>(a => a.Id == result.Id));
    }

    [Fact]
    public async Task Does_not_add_account_when_name_is_invalid()
    {
        var handler = new OpenAccountHandler(_accounts, new InlineUnitOfWork(), _clock);

        await Should.ThrowAsync<InvalidOwnerNameException>(
            () => handler.HandleAsync(new OpenAccountCommand(" "), TestContext.Current.CancellationToken));

        _accounts.DidNotReceive().Add(Arg.Any<Account>());
    }

    [Fact]
    public async Task Get_returns_account_when_it_exists()
    {
        var account = Account.Open("Maria", Now);
        _accounts.GetByIdAsync(account.Id, Arg.Any<CancellationToken>()).Returns(account);
        var handler = new GetAccountHandler(_accounts);

        var result = await handler.HandleAsync(account.Id, TestContext.Current.CancellationToken);

        result.ShouldBe(AccountResult.From(account));
    }

    [Fact]
    public async Task Get_throws_not_found_when_account_does_not_exist()
    {
        _accounts.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Account?)null);
        var handler = new GetAccountHandler(_accounts);

        await Should.ThrowAsync<AccountNotFoundException>(
            () => handler.HandleAsync(Guid.NewGuid(), TestContext.Current.CancellationToken));
    }
}
