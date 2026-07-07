namespace WorldRank;

public interface IPlayerRepository
{
    void AddPlayer(Player p);
    Player? FindPlayer(int playerId);
    Player? FindByName(string name);
    bool DeletePlayer(int playerId);
    IEnumerable<Player> GetAllSortedByScore();
    IDictionary<int, List<Player>> GroupPlayersByScore(); // this one is optional
}
