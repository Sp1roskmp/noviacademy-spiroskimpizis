using MediatR;
using WorldRank.Application.Services;

namespace WorldRank.Application.Players.Queries.GetPlayerId;

public class GetPlayerByIdQueryHandler : IRequestHandler<GetPlayerByIdQuery, PlayerDto?>
{
    private readonly PlayerService _players;

    public GetPlayerByIdQueryHandler(PlayerService players) => _players = players;

    public async Task<PlayerDto?> Handle(GetPlayerByIdQuery request, CancellationToken ct)
    {
        var player = await _players.GetPlayerAsync(request.PlayerId, ct);
        return player is null ? null : new PlayerDto(player.Id, player.Name, player.Score);
    }
}
