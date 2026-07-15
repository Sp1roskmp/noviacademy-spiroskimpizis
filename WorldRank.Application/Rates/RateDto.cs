using WorldRank.Domain.Enums;

namespace WorldRank.Application.Rates;

// Anti-corruption layer output: the external feed's shape never leaves the gateway;
// the rest of the app only ever sees this DTO.
public record RateDto(Currency Currency, decimal Rate, DateTime FetchedAtUtc);
