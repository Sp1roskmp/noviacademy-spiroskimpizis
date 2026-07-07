namespace WorldRank;

public class InMemoryPlayerRepository : IPlayerRepository
{
    private readonly List<Player> _players = new();
    private int _nextId = 1;

    public void AddPlayer(Player p)
    {
        if (p is null)
            throw new ArgumentNullException(nameof(p), "Player cannot be null.");
        p.Id = _nextId++;
        _players.Add(p);
    }

    public Player? FindPlayer(int playerId) =>
        _players.FirstOrDefault(p => p.Id == playerId);

    public Player? FindByName(string name) =>
        _players.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public bool DeletePlayer(int playerId)
    {
        var player = _players.FirstOrDefault(p => p.Id == playerId);
        if (player is null)
            return false;

        _players.Remove(player);
        return true;
    }

    public IEnumerable<Player> GetAllSortedByScore() =>
        _players.OrderByDescending(p => p.Score);

    public IDictionary<int, List<Player>> GroupPlayersByScore() =>
        _players
            .OrderByDescending(p => p.Score)
            .GroupBy(p => p.Score)
            .ToDictionary(g => g.Key, g => g.ToList());
}
