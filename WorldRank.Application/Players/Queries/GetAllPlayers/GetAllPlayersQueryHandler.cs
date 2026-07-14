using MediatR;
using WorldRank.Application.Services;

namespace WorldRank.Application.Players.Queries.GetAllPlayers;

public class GetAllPlayersQueryHandler : IRequestHandler<GetAllPlayersQuery, List<PlayerDto>>
{
    private readonly PlayerService _players;

    public GetAllPlayersQueryHandler(PlayerService players) => _players = players;

    public async Task<List<PlayerDto>> Handle(GetAllPlayersQuery request, CancellationToken ct)
    {
        var players = await _players.GetAllPlayersAsync(ct);
        return players.Select(p => new PlayerDto(p.Id, p.Name, p.Score)).ToList();
    }
}
