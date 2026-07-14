using MediatR;
using WorldRank.Application.Services;

namespace WorldRank.Application.Players.CreatePlayer;

// KISS: the handler is a thin adapter over the existing PlayerService (still used by the console app),
// so the write-through/cache logic lives in exactly one place.
public class CreatePlayerCommandHandler : IRequestHandler<CreatePlayerCommand, PlayerDto>
{
    private readonly PlayerService _players;

    public CreatePlayerCommandHandler(PlayerService players) => _players = players;

    public async Task<PlayerDto> Handle(CreatePlayerCommand request, CancellationToken ct)
    {
        var player = await _players.CreatePlayerAsync(request.Name, request.Score, ct);
        return new PlayerDto(player.Id, player.Name, player.Score);
    }
}
