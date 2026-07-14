using MediatR;

namespace WorldRank.Application.Players.Queries.GetAllPlayers;

public record GetAllPlayersQuery() : IRequest<List<PlayerDto>>;
