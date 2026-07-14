namespace WorldRank.Application.Players;

// Read/write model exposed by handlers — keeps the Domain.Player entity out of the API contract.
public record PlayerDto(int Id, string Name, int Score);
