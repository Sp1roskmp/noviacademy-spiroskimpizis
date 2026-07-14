using MediatR;

namespace WorldRank.Application.Players.Queries.GetPlayerId;

// Query = read, no side effects. Returns null when the player does not exist.
public record GetPlayerByIdQuery(int PlayerId) : IRequest<PlayerDto?>;
