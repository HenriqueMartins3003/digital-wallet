using Wallet.Domain.Accounts;
using Wallet.Domain.Exceptions;

namespace Wallet.UnitTests.Domain;

public class AccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    public static TheoryData<decimal> InvalidAmounts => new() { 0m, -10m, 10.001m };

    [Fact]
    public void Open_creates_account_with_zero_balance()
    {
        var account = Account.Open("  Maria Silva  ", Now);

        account.Id.ShouldNotBe(Guid.Empty);
        account.OwnerName.ShouldBe("Maria Silva");
        account.Balance.ShouldBe(0m);
        account.CreatedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Open_rejects_blank_owner_name(string ownerName)
    {
        Should.Throw<InvalidOwnerNameException>(() => Account.Open(ownerName, Now));
    }

    [Fact]
    public void Open_rejects_owner_name_longer_than_limit()
    {
        var tooLong = new string('a', Account.OwnerNameMaxLength + 1);

        Should.Throw<InvalidOwnerNameException>(() => Account.Open(tooLong, Now));
    }

    [Fact]
    public void Deposit_increases_balance()
    {
        var account = Account.Open("Maria", Now);

        account.Deposit(100.50m);
        account.Deposit(0.50m);

        account.Balance.ShouldBe(101m);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public void Deposit_rejects_invalid_amount(decimal amount)
    {
        var account = Account.Open("Maria", Now);

        Should.Throw<InvalidAmountException>(() => account.Deposit(amount));
        account.Balance.ShouldBe(0m);
    }

    [Fact]
    public void TransferTo_moves_amount_between_accounts()
    {
        var source = AccountWithBalance(100m);
        var destination = AccountWithBalance(20m);

        source.TransferTo(destination, 30m);

        source.Balance.ShouldBe(70m);
        destination.Balance.ShouldBe(50m);
    }

    [Fact]
    public void TransferTo_allows_transferring_the_whole_balance()
    {
        var source = AccountWithBalance(100m);
        var destination = AccountWithBalance(0m);

        source.TransferTo(destination, 100m);

        source.Balance.ShouldBe(0m);
        destination.Balance.ShouldBe(100m);
    }

    [Fact]
    public void TransferTo_rejects_amount_above_balance_and_keeps_both_balances()
    {
        var source = AccountWithBalance(100m);
        var destination = AccountWithBalance(20m);

        Should.Throw<InsufficientFundsException>(() => source.TransferTo(destination, 100.01m));

        source.Balance.ShouldBe(100m);
        destination.Balance.ShouldBe(20m);
    }

    [Fact]
    public void TransferTo_rejects_transfer_to_same_account()
    {
        var account = AccountWithBalance(100m);

        Should.Throw<SameAccountTransferException>(() => account.TransferTo(account, 10m));
        account.Balance.ShouldBe(100m);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public void TransferTo_rejects_invalid_amount(decimal amount)
    {
        var source = AccountWithBalance(100m);
        var destination = AccountWithBalance(0m);

        Should.Throw<InvalidAmountException>(() => source.TransferTo(destination, amount));
        source.Balance.ShouldBe(100m);
        destination.Balance.ShouldBe(0m);
    }

    private static Account AccountWithBalance(decimal balance)
    {
        var account = Account.Open("Test", Now);
        if (balance > 0)
        {
            account.Deposit(balance);
        }

        return account;
    }
}
