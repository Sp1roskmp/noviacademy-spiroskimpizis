using MediatR;

namespace WorldRank.Application.Players.CreatePlayer;

// Command = intent to change state. Sending it yields the created player as a DTO.
public record CreatePlayerCommand(string Name, int Score) : IRequest<PlayerDto>;
