namespace WorldRank.Exceptions;

// Base type for every wallet-domain error. Catching this catches the whole family.
public class WalletException : Exception
{
    public WalletException() { }
    public WalletException(string message) : base(message) { }
    public WalletException(string message, Exception inner) : base(message, inner) { }
}
