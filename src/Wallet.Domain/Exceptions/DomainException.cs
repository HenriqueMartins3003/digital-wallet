namespace Wallet.Domain.Exceptions;

/// <summary>
/// Base for business rule violations. The API turns these into 422 responses.
/// </summary>
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class InvalidAmountException(decimal amount)
    : DomainException("invalid_amount", $"Amount must be greater than zero with at most 2 decimal places. Received: {amount}.");

public sealed class InvalidOwnerNameException()
    : DomainException("invalid_owner_name", $"Owner name is required and must have at most {Accounts.Account.OwnerNameMaxLength} characters.");

public sealed class InsufficientFundsException(Guid accountId)
    : DomainException("insufficient_funds", $"Account {accountId} does not have enough balance for this operation.");

public sealed class SameAccountTransferException(Guid accountId)
    : DomainException("same_account_transfer", $"Account {accountId} cannot transfer to itself.");
