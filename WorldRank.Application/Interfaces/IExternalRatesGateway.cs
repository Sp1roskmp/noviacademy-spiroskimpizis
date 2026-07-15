using WorldRank.Application.Rates;

namespace WorldRank.Application.Interfaces;

// Port for the external exchange-rates feed. Application owns the contract (anti-corruption
// layer); Infrastructure implements it with a typed HttpClient + Polly policies.
public interface IExternalRatesGateway
{
    Task<IReadOnlyList<RateDto>> GetLatestRatesAsync(CancellationToken ct = default);
}
