using Microsoft.AspNetCore.Mvc;
using WorldRank.Application.Services;

namespace WorldRank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlayersController : ControllerBase
{
    private readonly PlayerService _players;

    public PlayersController(PlayerService players) => _players = players;

    // POST api/players -> 201 Created
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePlayerRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Problem("Name is required.", statusCode: 400);

        var player = await _players.CreatePlayerAsync(request.Name, request.Score, ct);
        return CreatedAtAction(nameof(GetById), new { playerId = player.Id },
            new PlayerResponse(player.Id, player.Name, player.Score));
    }

    // GET api/players/{playerId} -> 200 / 404
    [HttpGet("{playerId:int}")]
    public async Task<IActionResult> GetById(int playerId, CancellationToken ct)
    {
        var player = await _players.GetPlayerAsync(playerId, ct);
        if (player is null)
            return Problem($"Player {playerId} was not found.", statusCode: 404);

        return Ok(new PlayerResponse(player.Id, player.Name, player.Score));
    }

    // GET api/players -> 200 (empty list is still 200)
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var players = await _players.GetAllPlayersAsync(ct);
        return Ok(players.Select(p => new PlayerResponse(p.Id, p.Name, p.Score)));
    }
}

public record CreatePlayerRequest(string Name, int Score);
public record PlayerResponse(int Id, string Name, int Score);