namespace WorldRank.Domain.Exceptions;

public class WorldRankException : Exception
{
    public WorldRankException(string message) : base(message) { }

    public WorldRankException(string message, Exception innerException) : base(message, innerException) { } 

}