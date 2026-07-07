namespace WorldRank;

public class Wallet
{
    // Balance has a private setter to prevent external modification, ensuring encapsulation.
    public decimal Balance { get; private set; }

    public Currency Currency { get; }
    public bool IsBlocked { get; private set; }

    public Wallet(Currency currency, decimal initialBalance = 0)
    {
        if (initialBalance < 0)
            throw new ArgumentOutOfRangeException(nameof(initialBalance), "Initial balance cannot be negative.");

        Currency = currency;
        Balance = initialBalance;
    }

    public void Deposit(decimal amount)
    {
        if (IsBlocked)
            throw new InvalidOperationException("Wallet is blocked. Cannot deposit funds.");
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Deposit amount must be positive.");

        Balance += amount;
    }

    public void Withdraw(decimal amount)
    {
        if (IsBlocked)
            throw new InvalidOperationException("Wallet is blocked. Cannot withdraw funds.");
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Withdrawal amount must be positive.");
        if (amount > Balance)
            throw new InvalidOperationException("Insufficient funds — balance cannot go negative.");

        Balance -= amount;
    }

    public void Block() => IsBlocked = true;
    public void Unblock() => IsBlocked = false;

    public override string ToString() =>
        $"{Currency}: {Balance:0.00}{(IsBlocked ? " (BLOCKED)" : "")}";
}
