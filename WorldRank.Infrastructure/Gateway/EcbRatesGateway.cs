using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using WorldRank.Application.Interfaces;
using WorldRank.Application.Rates;
using WorldRank.Domain.Enums;

namespace WorldRank.Infrastructure.Gateway;

// Typed HTTP client for the ECB daily reference-rate feed (XML, EUR-based, no API key).
// The HttpClient is handed in by IHttpClientFactory - never new'ed here (socket exhaustion).
public class EcbRatesGateway : IExternalRatesGateway
{
    // The feed's elements live in a DEFAULT XML namespace - queries silently return
    // nothing without it (the classic gotcha from the Day 8 deck).
    private static readonly XNamespace Ns = "http://www.ecb.int/vocabulary/2002-08-01/eurofxref";

    private readonly HttpClient _http;
    private readonly ILogger<EcbRatesGateway> _logger;

    public EcbRatesGateway(HttpClient http, ILogger<EcbRatesGateway> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RateDto>> GetLatestRatesAsync(CancellationToken ct = default)
    {
        using var response = await _http.GetAsync("stats/eurofxref/eurofxref-daily.xml", ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var document = await XDocument.LoadAsync(stream, LoadOptions.None, ct);

        var fetchedAtUtc = DateTime.UtcNow;
        var rates = new List<RateDto> { new(Currency.EUR, 1m, fetchedAtUtc) }; // base currency

        // <Cube currency="USD" rate="1.08"/> - keep only currencies our domain knows.
        foreach (var cube in document.Descendants(Ns + "Cube"))
        {
            var currencyAttr = cube.Attribute("currency")?.Value;
            var rateAttr = cube.Attribute("rate")?.Value;

            if (currencyAttr is null || rateAttr is null)
                continue;

            if (Enum.TryParse<Currency>(currencyAttr, ignoreCase: true, out var currency)
                && decimal.TryParse(rateAttr, System.Globalization.CultureInfo.InvariantCulture, out var rate))
            {
                rates.Add(new RateDto(currency, rate, fetchedAtUtc));
            }
        }

        _logger.LogInformation("ECB feed parsed: {Count} rates matched our currencies", rates.Count);
        return rates;
    }
}
