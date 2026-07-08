namespace WorldRank.Exceptions;

public class InsufficientFundsException : WalletException
{
    public decimal Balance { get; }
    public decimal Requested { get; }

    public InsufficientFundsException(decimal balance, decimal requested)
        : base($"Insufficient funds: balance is {balance}, but {requested} was requested.")
    {
        Balance = balance;
        Requested = requested;
    }
}
