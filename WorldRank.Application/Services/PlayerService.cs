using Microsoft.Extensions.Logging;
using WorldRank.Application.Interfaces;
using WorldRank.Domain.Entities;

namespace WorldRank.Application.Services;

public class PlayerService
{
    private const string AllPlayersKey = "players:all";
    private static string PlayerKey(int playerId) => $"player:{playerId}";

    private readonly IPlayerRepository _playerRepository;
    private readonly ICache _cache;
    private readonly ILogger<PlayerService> _logger;

    public PlayerService(IPlayerRepository playerRepository, ICache cache, ILogger<PlayerService> logger)
    {
        _playerRepository = playerRepository;
        _cache = cache;
        _logger = logger;
    }

    public void AddPlayer()
    {
        Console.Write("Name: ");
        var name = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("Name cannot be empty.");
            return;
        }

        Console.Write("Score: ");
        var scoreInput = Console.ReadLine();
        if (!int.TryParse(scoreInput, out var score))
        {
            Console.WriteLine("Score must be a whole number.");
            return;
        }

        var player = new Player(GeneratePlayerId(), name);
        player.AddScore(score);
        _playerRepository.AddPlayerAsync(player).GetAwaiter().GetResult();
        Console.WriteLine("Player added successfully.");
    }

    public void ListPlayers()
    {
        var all = _playerRepository.GetAllPlayersAsync().GetAwaiter().GetResult().ToList();

        if (all.Count == 0)
        {
            Console.WriteLine("No players registered.");
            return;
        }

        foreach (var player in all)
            Console.WriteLine(player);
    }

    public void ListPlayersByScore()
    {
        var groups = _playerRepository.GroupPlayersByScoreAsync().GetAwaiter().GetResult().ToList();

        if (groups.Count == 0)
        {
            Console.WriteLine("No players registered.");
            return;
        }

        foreach (var group in groups)
        {
            Console.WriteLine($"Score {group.Key}:");
            foreach (var player in group)
                Console.WriteLine($"  {player}");
        }
    }

    public void FindPlayerByName()
    {
        Console.Write("Search by name: ");
        var term = Console.ReadLine() ?? string.Empty;

        var player = _playerRepository.GetAllPlayersAsync().GetAwaiter().GetResult()
            .FirstOrDefault(p => p.Name.Equals(term, StringComparison.OrdinalIgnoreCase));

        Console.WriteLine(player is null ? "No player found." : player.ToString());
    }

    public void FindPlayerById()
    {
        var playerId = Prompts.PromptPlayerId();
        if (playerId is null)
            return;

        var player = _playerRepository.FindPlayerAsync(playerId.Value).GetAwaiter().GetResult();

        Console.WriteLine(player is null ? "No player found." : player.ToString());
    }

    public void DeletePlayer()
    {
        var playerId = Prompts.PromptPlayerId();
        if (playerId is null)
            return;

        _playerRepository.DeletePlayerAsync(playerId.Value).GetAwaiter().GetResult();
        Console.WriteLine("Player deleted (if it existed).");
    }

    // Generates a random, unique player id (avoids collisions with already-registered players).
    private int GeneratePlayerId()
    {
        var existingIds = _playerRepository.GetAllPlayersAsync().GetAwaiter().GetResult().Select(p => p.Id).ToHashSet();

        int id;
        do
        {
            id = Random.Shared.Next(1, int.MaxValue);
        }
        while (existingIds.Contains(id));

        return id;
    }

    // ---------- API-facing methods (async, data-in/data-out; caching lives here) ----------

    // CACHE-ASIDE read: cache -> miss -> DB -> populate (60s TTL).
    public async Task<Player?> GetPlayerAsync(int playerId, CancellationToken ct = default)
    {
        var key = PlayerKey(playerId);

        var cached = await _cache.GetAsync<Player>(key, ct);
        if (cached is not null)
        {
            _logger.LogInformation("Cache HIT for {Key}", key);
            return cached;
        }

        _logger.LogInformation("Cache MISS for {Key} — querying the database", key);
        var player = await _playerRepository.FindPlayerAsync(playerId, ct);

        if (player is not null)
            await _cache.SetAsync(key, player, TimeSpan.FromSeconds(60), ct);

        return player;
    }

    public async Task<List<Player>> GetAllPlayersAsync(CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync<List<Player>>(AllPlayersKey, ct);
        if (cached is not null)
        {
            _logger.LogInformation("Cache HIT for {Key}", AllPlayersKey);
            return cached;
        }

        _logger.LogInformation("Cache MISS for {Key} — querying the database", AllPlayersKey);
        var players = (await _playerRepository.GetAllPlayersAsync(ct)).ToList();

        await _cache.SetAsync(AllPlayersKey, players, TimeSpan.FromSeconds(60), ct);
        return players;
    }

    // WRITE-THROUGH: creating a player invalidates the cached list that now misses a member.
    public async Task<Player> CreatePlayerAsync(string name, int score, CancellationToken ct = default)
    {
        var player = new Player(await GeneratePlayerIdAsync(ct), name);
        player.AddScore(score);

        await _playerRepository.AddPlayerAsync(player, ct);
        await _cache.RemoveAsync(AllPlayersKey, ct);

        return player;
    }

    private async Task<int> GeneratePlayerIdAsync(CancellationToken ct)
    {
        var existingIds = (await _playerRepository.GetAllPlayersAsync(ct))
            .Select(p => p.Id)
            .ToHashSet();

        int id;
        do
        {
            id = Random.Shared.Next(1, int.MaxValue);
        }
        while (existingIds.Contains(id));

        return id;
    }
}
