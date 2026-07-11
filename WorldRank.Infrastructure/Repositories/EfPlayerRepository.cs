using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WorldRank.Application.Interfaces;
using WorldRank.Domain.Entities;
using WorldRank.Infrastructure.Persistence.Context;

namespace WorldRank.Infrastructure.Repositories;

public class EfPlayerRepository : IPlayerRepository
{
    private readonly WorldRankDbContext _db;
    private readonly ILogger<EfPlayerRepository> _logger;

    public EfPlayerRepository(WorldRankDbContext db, ILogger<EfPlayerRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public void AddPlayer(Player player)
    {
        _db.Players.Add(player);      // state: Added
        _db.SaveChanges();            //  -> INSERT
        _logger.LogInformation("Player {PlayerId} ({Name}) added with score {Score}", player.Id, player.Name, player.Score);
    }

    public IEnumerable<Player> GetAllPlayers()
    {
        // Read-only query -> skip the change tracker
        return _db.Players.AsNoTracking().ToList();
    }

    public void DeletePlayer(int playerId)
    {
        var player = _db.Players.FirstOrDefault(p => p.Id == playerId);

        if (player is null)
        {
            _logger.LogWarning("Delete skipped: player {PlayerId} not found", playerId);
            return;
        }

        _db.Players.Remove(player);   // state: Deleted
        _db.SaveChanges();            //  -> DELETE (wallets cascade)
        _logger.LogInformation("Player {PlayerId} deleted", playerId);
    }

    public Player? FindPlayer(int playerId)
    {
        return _db.Players.AsNoTracking().FirstOrDefault(p => p.Id == playerId);
    }

    public IEnumerable<IGrouping<int, Player>> GroupPlayersByScore()
    {
        // Materialise first (ToList), then group in memory — grouping into
        // IGrouping<,> has no direct SQL translation without an aggregate.
        return _db.Players.AsNoTracking()
            .ToList()
            .GroupBy(player => player.Score)
            .OrderByDescending(group => group.Key);
    }
}
