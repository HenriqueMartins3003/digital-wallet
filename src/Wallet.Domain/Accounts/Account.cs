using Wallet.Domain.Exceptions;

namespace Wallet.Domain.Accounts;

public sealed class Account
{
    public const int OwnerNameMaxLength = 100;

    public Guid Id { get; private set; }
    public string OwnerName { get; private set; }
    public decimal Balance { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    // Used by EF Core when loading from the database.
    private Account()
    {
        OwnerName = string.Empty;
    }

    private Account(Guid id, string ownerName, DateTimeOffset createdAt)
    {
        Id = id;
        OwnerName = ownerName;
        CreatedAt = createdAt;
    }

    public static Account Open(string ownerName, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(ownerName) || ownerName.Trim().Length > OwnerNameMaxLength)
        {
            throw new InvalidOwnerNameException();
        }

        // Version 7 GUIDs are time-ordered, so inserts stay sequential in the MySQL primary key index.
        return new Account(Guid.CreateVersion7(createdAt), ownerName.Trim(), createdAt);
    }

    public void Deposit(decimal amount)
    {
        EnsureValidAmount(amount);
        Balance += amount;
    }

    public void TransferTo(Account destination, decimal amount)
    {
        ArgumentNullException.ThrowIfNull(destination);
        EnsureValidAmount(amount);

        if (destination.Id == Id)
        {
            throw new SameAccountTransferException(Id);
        }

        if (amount > Balance)
        {
            throw new InsufficientFundsException(Id);
        }

        Balance -= amount;
        destination.Balance += amount;
    }

    private static void EnsureValidAmount(decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
        {
            throw new InvalidAmountException(amount);
        }
    }
}
