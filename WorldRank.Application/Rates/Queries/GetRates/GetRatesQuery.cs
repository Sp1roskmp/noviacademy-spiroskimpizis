using MediatR;

namespace WorldRank.Application.Rates.Queries.GetRates;

public record GetRatesQuery : IRequest<List<RateDto>>;
