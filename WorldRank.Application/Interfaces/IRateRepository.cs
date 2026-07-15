using WorldRank.Domain.Entities;

namespace WorldRank.Application.Interfaces;

public interface IRateRepository
{
    Task<List<ExchangeRate>> GetAllAsync(CancellationToken ct = default);
}
