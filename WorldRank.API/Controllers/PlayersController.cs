using MediatR;
using Microsoft.AspNetCore.Mvc;
using WorldRank.Application.Players.CreatePlayer;
using WorldRank.Application.Players.Queries.GetAllPlayers;
using WorldRank.Application.Players.Queries.GetPlayerId;

namespace WorldRank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlayersController : ControllerBase
{
    // ISender is the send-only half of IMediator - all the controller needs.
    private readonly ISender _sender;

    public PlayersController(ISender sender) => _sender = sender;

    // POST api/players -> 201 Created
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePlayerRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Problem("Name is required.", statusCode: 400);

        var player = await _sender.Send(new CreatePlayerCommand(request.Name, request.Score), ct);
        return CreatedAtAction(nameof(GetById), new { playerId = player.Id }, player);
    }

    // GET api/players/{playerId} -> 200 / 404
    [HttpGet("{playerId:int}")]
    public async Task<IActionResult> GetById(int playerId, CancellationToken ct)
    {
        var player = await _sender.Send(new GetPlayerByIdQuery(playerId), ct);
        return player is null
            ? Problem($"Player {playerId} was not found.", statusCode: 404)
            : Ok(player);
    }

    // GET api/players -> 200 (empty list is still 200)
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var players = await _sender.Send(new GetAllPlayersQuery(), ct);
        return Ok(players);
    }
}

public record CreatePlayerRequest(string Name, int Score);
