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

    public async Task AddPlayerAsync(Player player, CancellationToken ct = default)
    {
        _db.Players.Add(player);      // state: Added
        await _db.SaveChangesAsync(ct);            //  -> INSERT
    }

    public async Task<Player?> FindPlayerAsync(int playerId, CancellationToken ct = default)
    {
        return await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, ct);
    }

    public async Task<IEnumerable<Player>> GetAllPlayersAsync(CancellationToken ct = default)
    {
        return await _db.Players.AsNoTracking().ToListAsync(ct);
    }

    public async Task DeletePlayerAsync(int playerId, CancellationToken ct = default) 
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.Id == playerId, ct);

        if (player is null)
        {
            _logger.LogWarning("Delete skipped: {PlayerId} not found.", playerId);
            return;
        }

        _db.Players.Remove(player); // state: Deleted
        await _db.SaveChangesAsync(ct); // -> DELETE
        _logger.LogInformation("Player {PlayerId} deleted successfully.", playerId);
    }

    public async Task<IEnumerable<IGrouping<int, Player>>> GroupPlayersByScoreAsync(CancellationToken ct = default)
    {
        var players = await _db.Players.AsNoTracking().ToListAsync(ct);
        return players
            .GroupBy(player => player.Score)
            .OrderByDescending(group => group.Key);
    }
}
